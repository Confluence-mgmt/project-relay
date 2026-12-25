using System;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Blue and red for four kinds of eyes: on the map, and for writing on the dark grounds of <see cref="Look"/>. SettingsColourTests checks by numbers, with
    /// what such eyes see, that the two teams, the ground and the gold of the own things can be told apart, and also without any colour.
    /// </summary>
    public readonly struct TeamColours
    {
        private TeamColours(Color blue, Color red, Color blueInk, Color redInk)
        {
            Blue = blue;
            Red = red;
            BlueInk = blueInk;
            RedInk = redInk;
        }

        /// <summary>Those that the player has chosen. <see cref="Palette.Of"/> and <see cref="Look.Of"/> give them to everything that has the colour of a team.</summary>
        public static TeamColours Now { get; set; } = Of(ColourSight.Usual);

        /// <summary>On the map, in place of those of <see cref="Palette"/>.</summary>
        public Color Blue { get; }

        public Color Red { get; }

        /// <summary>For letters and lines of the interface, in place of those of <see cref="Look"/>.</summary>
        public Color BlueInk { get; }

        public Color RedInk { get; }

        public static TeamColours Of(ColourSight sight)
        {
            switch (sight)
            {
                case ColourSight.Usual: return new TeamColours(Palette.Blue, Palette.Red, Look.Blue, Look.Red);
                case ColourSight.Protan: return new TeamColours(new Color(0.10f, 0.32f, 1f), new Color(1f, 0.65f, 0.50f), new Color(0.42f, 0.67f, 1f), new Color(1f, 0.50f, 0.40f));
                case ColourSight.Deutan: return new TeamColours(new Color(0.10f, 0.32f, 1f), new Color(1f, 0.65f, 0.60f), new Color(0.42f, 0.67f, 1f), new Color(1f, 0.55f, 0.50f));
                case ColourSight.Tritan: return new TeamColours(new Color(0f, 0.75f, 0.80f), new Color(0.85f, 0.10f, 0.15f), new Color(0.25f, 0.82f, 0.88f), new Color(1f, 0.50f, 0.55f));
                default: throw new ArgumentOutOfRangeException(nameof(sight));
            }
        }
    }
}
