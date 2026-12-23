using System;
using NUnit.Framework;
using UnityEngine;

namespace Relay.Game.Tests
{
    /// <summary>
    /// T-114: who is who for eyes that see some colours alike. What such eyes see is worked out as in Machado, Oliveira and Fernandes, "A Physiologically-based
    /// Model for Simulation of Color Vision Deficiency" (2009), at full strength. How far two colours are apart is the plain distance in CIE Lab: 2 is the
    /// least that anybody sees, 100 is black and white.
    /// </summary>
    public class SettingsColourTests
    {
        private static readonly double[,] Protan = { { 0.152286, 1.052583, -0.204868 }, { 0.114503, 0.786281, 0.099216 }, { -0.003882, -0.048116, 1.051998 } };
        private static readonly double[,] Deutan = { { 0.367322, 0.860646, -0.227968 }, { 0.280085, 0.672501, 0.047413 }, { -0.011820, 0.042940, 0.968881 } };
        private static readonly double[,] Tritan = { { 1.255528, -0.076749, -0.178779 }, { -0.078411, 0.930809, 0.147602 }, { 0.004733, 0.691367, 0.303900 } };
        private static readonly double[,] ToXyz = { { 0.4124564, 0.3575761, 0.1804375 }, { 0.2126729, 0.7151522, 0.0721750 }, { 0.0193339, 0.1191920, 0.9503041 } };

        private static double[,] MatrixOf(ColourSight sight) => sight == ColourSight.Protan ? Protan : sight == ColourSight.Deutan ? Deutan : sight == ColourSight.Tritan ? Tritan : null;

        private static double Linear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

        private static double[] Times(double[,] m, double[] v)
        {
            var result = new double[3];
            for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) result[i] += m[i, k] * v[k];
            return result;
        }

        private static double[] Lab(Color colour, ColourSight eyes)
        {
            double[] light = { Linear(colour.r), Linear(colour.g), Linear(colour.b) };
            if (MatrixOf(eyes) is double[,] seen) light = Array.ConvertAll(Times(seen, light), v => Math.Min(1, Math.Max(0, v)));
            double[] xyz = Times(ToXyz, light);
            double x = F(xyz[0] / 0.95047), y = F(xyz[1]), z = F(xyz[2] / 1.08883);
            return new[] { 116 * y - 16, 500 * (x - y), 200 * (y - z) };
            double F(double t) => t > 216.0 / 24389 ? Math.Pow(t, 1.0 / 3) : (24389.0 / 27 * t + 16) / 116;
        }

        private static double Apart(Color a, Color b, ColourSight eyes)
        {
            double[] one = Lab(a, eyes), two = Lab(b, eyes);
            return Math.Sqrt(Math.Pow(one[0] - two[0], 2) + Math.Pow(one[1] - two[1], 2) + Math.Pow(one[2] - two[2], 2));
        }

        // As in the WCAG: 4.5 for letters that are read.
        private static double Contrast(Color a, Color b)
        {
            double one = Light(a), two = Light(b);
            return (Math.Max(one, two) + 0.05) / (Math.Min(one, two) + 0.05);
            double Light(Color c) => 0.2126 * Linear(c.r) + 0.7152 * Linear(c.g) + 0.0722 * Linear(c.b);
        }

        /// <summary>The measure itself: known distances, grey stays grey for all eyes, and red and green come together for the two common kinds.</summary>
        [Test]
        public void The_measure()
        {
            Assert.AreEqual(100, Apart(Color.black, Color.white, ColourSight.Usual), 0.1);
            Assert.AreEqual(21, Contrast(Color.black, Color.white), 0.01);
            CollectionAssert.AreEqual(new[] { 53.24, 80.09, 67.20 }, Lab(new Color(1f, 0f, 0f), ColourSight.Usual), new Near(0.05));
            var grey = new Color(0.5f, 0.5f, 0.5f);
            Color red = new Color(0.80f, 0.35f, 0.20f), green = new Color(0.45f, 0.55f, 0.15f), blue = new Color(0.1f, 0.5f, 0.55f), teal = new Color(0.1f, 0.45f, 0.75f);
            foreach (ColourSight eyes in new[] { ColourSight.Protan, ColourSight.Deutan, ColourSight.Tritan }) CollectionAssert.AreEqual(Lab(grey, ColourSight.Usual), Lab(grey, eyes), new Near(0.05));
            Assert.Greater(Apart(red, green, ColourSight.Usual), 55);
            Assert.Less(Apart(red, green, ColourSight.Deutan), 30);
            Assert.Less(Apart(red, green, ColourSight.Protan), 30);
            Assert.Less(Apart(blue, teal, ColourSight.Tritan), Apart(blue, teal, ColourSight.Usual) / 2);
        }

        private sealed class Near : System.Collections.IComparer
        {
            private readonly double by;
            public Near(double by) => this.by = by;
            public int Compare(object x, object y) => Math.Abs((double)x - (double)y) <= by ? 0 : 1;
        }

        /// <summary>For each kind of eyes, with its own set: on the map.</summary>
        [TestCase(ColourSight.Protan)]
        [TestCase(ColourSight.Deutan)]
        [TestCase(ColourSight.Tritan)]
        public void On_the_map(ColourSight sight)
        {
            TeamColours team = TeamColours.Of(sight);
            Assert.Greater(Apart(team.Blue, team.Red, sight), 90, "blue and red");
            foreach (Color colour in new[] { team.Blue, team.Red })
            {
                Assert.Greater(Apart(colour, Palette.Ground, sight), 25, $"{colour} on the ground");
                Assert.Greater(Apart(colour, Palette.Forest, sight), 40, $"{colour} on the forest");
                Assert.Greater(Apart(colour, Palette.Gold, sight), 40, $"{colour} and gold");
            }
            // A picture without any colour: one of them is clearly lighter.
            Assert.Greater(Math.Abs(Lab(team.Blue, ColourSight.Usual)[0] - Lab(team.Red, ColourSight.Usual)[0]), 20, "in grey");
        }

        /// <summary>And in the windows, where letters are read and brass means "yours".</summary>
        [TestCase(ColourSight.Protan)]
        [TestCase(ColourSight.Deutan)]
        [TestCase(ColourSight.Tritan)]
        public void In_the_windows(ColourSight sight)
        {
            TeamColours team = TeamColours.Of(sight);
            Assert.Greater(Apart(team.BlueInk, team.RedInk, sight), 60, "blue and red");
            foreach (Color colour in new[] { team.BlueInk, team.RedInk })
            {
                Assert.Greater(Apart(colour, Look.Brass, sight), 22, $"{colour} and brass");
                Assert.Greater(Apart(colour, Look.Parchment, sight), 22, $"{colour} and parchment");
                foreach (Color ground in new[] { Look.Ink, Look.Plate, Look.Lit }) Assert.GreaterOrEqual(Contrast(colour, ground), 4.5, $"{colour} on {ground}");
            }
        }

        /// <summary>The point of it: each set does better for its eyes than the usual colours at the place where those fail, red beside gold and brass, or blue on the ground.</summary>
        [Test]
        public void Each_set_is_better_than_the_usual_colours()
        {
            TeamColours usual = TeamColours.Of(ColourSight.Usual);
            Assert.AreEqual((Palette.Blue, Palette.Red, Look.Blue, Look.Red), (usual.Blue, usual.Red, usual.BlueInk, usual.RedInk));
            foreach (ColourSight sight in new[] { ColourSight.Protan, ColourSight.Deutan, ColourSight.Tritan })
                Assert.Greater(Weakest(TeamColours.Of(sight), sight), Weakest(usual, sight) * 1.2, $"{sight}");

            static double Weakest(TeamColours t, ColourSight eyes) => Math.Min(
                Math.Min(Apart(t.Red, Palette.Gold, eyes), Apart(t.Blue, Palette.Ground, eyes)),
                Math.Abs(Lab(t.Blue, eyes)[0] - Lab(t.Red, eyes)[0]) * 2);
        }
    }
}
