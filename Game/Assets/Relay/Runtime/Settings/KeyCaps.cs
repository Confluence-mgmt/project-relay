namespace Relay.Game
{
    /// <summary>What stands on the keys that the player has chosen, for everything on the screen that names one. A screen without settings names those of the start.</summary>
    public static class KeyCaps
    {
        private static readonly string[] Names = new string[ActionInfo.All.Count], Shorts = new string[ActionInfo.All.Count];
        private static KeySet namesOf;
        private static int version, round;

        /// <summary>Another number whenever a name may have changed. Part of a <see cref="KeptText"/> that names a key.</summary>
        public static int Round
        {
            get
            {
                Learn();
                return round;
            }
        }

        /// <summary>For a line of text.</summary>
        public static string Of(GameAction action)
        {
            Learn();
            return Names[(int)action];
        }

        /// <summary>For a small box: three letters at most.</summary>
        public static string ShortOf(GameAction action)
        {
            Learn();
            return Shorts[(int)action];
        }

        /// <summary>The window has the focus again. He may have changed his keyboard meanwhile.</summary>
        public static void Forget() => namesOf = null;

        private static void Learn()
        {
            KeySet keys = DuelControls.Keys;
            if (namesOf == keys && version == keys.Version) return;
            (namesOf, version) = (keys, keys.Version);
            round++;
            for (int i = 0; i < Names.Length; i++)
            {
                GameKey first = keys.Of((GameAction)i, 0), key = first != GameKey.None ? first : keys.Of((GameAction)i, 1);
                Names[i] = KeyReader.NameOn(key);
                Shorts[i] = Names[i].Length <= 3 ? Names[i] : KeyNames.ShortOf(key);
            }
        }
    }
}
