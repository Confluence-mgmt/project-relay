using UnityEngine;

namespace Relay.Game
{
    /// <summary>The letters: Grenze, cut as if with a broad brush, for what is big and for names. Inter for everything that is read or counted.</summary>
    public enum Face { Text, Strong, Display }

    /// <summary>One way to write. There are only the ones in <see cref="Look"/>.</summary>
    public readonly struct Lettering
    {
        public Lettering(Face face, int size)
        {
            Face = face;
            Size = size;
        }

        public Face Face { get; }

        /// <summary>For 1080 lines.</summary>
        public int Size { get; }
    }

    /// <summary>
    /// How every window of the interface looks: letters, colours and distances, all in this one place. Ink and parchment, and brass for what
    /// is the player's own or can be pressed. The shop and the skill trees take theirs from here too.
    /// </summary>
    public static class Look
    {
        // What one writes with.
        public static readonly Lettering Title = new Lettering(Face.Display, 120), Heading = new Lettering(Face.Display, 40), Name = new Lettering(Face.Display, 27);
        public static readonly Lettering Number = new Lettering(Face.Strong, 23), Clock = new Lettering(Face.Strong, 30), Key = new Lettering(Face.Strong, 34), Body = new Lettering(Face.Text, 18), Small = new Lettering(Face.Text, 15), Caption = new Lettering(Face.Text, 14);

        // Grounds, from the one that lies on the game up to the one that is nearest.
        public static readonly Color Veil = new Color(0.03f, 0.05f, 0.07f, 0.80f);
        public static readonly Color Ink = new Color(0.06f, 0.09f, 0.12f); // solid, or the names of the heroes shine through
        public static readonly Color Plate = new Color(0.11f, 0.16f, 0.20f);
        public static readonly Color Lit = new Color(0.18f, 0.24f, 0.28f);
        public static readonly Color Hollow = new Color(0.05f, 0.07f, 0.10f); // where something will lie

        public static readonly Color Cover = new Color(0.02f, 0.03f, 0.05f, 0.75f); // what is not ready yet

        // Writing and marks.
        public static readonly Color Parchment = new Color(0.95f, 0.91f, 0.81f);
        public static readonly Color Quiet = new Color(0.62f, 0.65f, 0.64f);
        public static readonly Color Dim = new Color(0.38f, 0.41f, 0.42f); // what cannot be used
        public static readonly Color Brass = new Color(0.91f, 0.68f, 0.28f);
        public static readonly Color Ash = new Color(0.66f, 0.70f, 0.75f);
        public static readonly Color Blue = new Color(0.42f, 0.67f, 1f);
        public static readonly Color Red = new Color(1f, 0.47f, 0.38f);

        // Bars.
        public static readonly Color Life = new Color(0.25f, 0.62f, 0.29f), Shield = new Color(0.52f, 0.64f, 0.80f);

        /// <summary>Distances, for 1080 lines. Everything is a multiple of the small one.</summary>
        public const float Gap = 8f, Room = 16f, Wide = 32f;

        /// <summary>How round the corners are, and how thick a line is.</summary>
        public const float Corner = 4f, Line = 2f;

        /// <summary>Of a team, in the colours that the player can tell apart. <see cref="Red"/> itself also means danger.</summary>
        public static Color Of(Relay.Sim.Team team) => team == Relay.Sim.Team.Blue ? TeamColours.Now.BlueInk : TeamColours.Now.RedInk;

        private static readonly Font[] Fonts = new Font[3];
        private static readonly string[] Files = { "Interface/Inter-Medium", "Interface/Inter-SemiBold", "Interface/Grenze-SemiBold" };

        /// <summary>The letters of a face. Whatever they do not have, such as a name in another script, Unity takes from the PC.</summary>
        public static Font FontOf(Face face)
        {
            ref Font font = ref Fonts[(int)face];
            if (font == null) font = Resources.Load<Font>(Files[(int)face]);
            return font;
        }
    }
}
