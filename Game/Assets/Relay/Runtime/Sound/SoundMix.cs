using System;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>How loud, how dull and how far to the side something sounds. The same rule as Tools/sound/mix.py, with the numbers of <see cref="SoundTable"/>.</summary>
    public static class SoundMix
    {
        // So that it is 6 dB down at Half and gone at Silent, without a step on the way.
        private static readonly double Bend = Math.Log10(Math.Pow(10, -6 / 20.0)) / Math.Log10(1 - Part(SoundTable.Half));

        private static double Part(float metres) => Math.Min(1, Math.Max(0, (metres - SoundTable.Full) / (SoundTable.Silent - SoundTable.Full)));

        /// <summary>From 0 to 1.</summary>
        /// <param name="metres">From the middle of the screen.</param>
        public static float Gain(float decibels, float metres) => (float)(Math.Pow(1 - Part(metres), Bend) * Math.Pow(10, decibels / 20.0));

        /// <summary>The low-pass in hertz: what is far away is duller, not only quieter.</summary>
        public static float Dullness(float metres) => (float)(SoundTable.DullNear * Math.Pow(SoundTable.DullFar / SoundTable.DullNear, Part(metres)));

        /// <summary>From -1, left, to 1.</summary>
        public static float Side(float metresEast) => Math.Max(-1f, Math.Min(1f, metresEast / (CameraFraming.WidestMetres / 2f))) * SoundTable.Pan;

        /// <summary>What the great blows leave of everything else.</summary>
        /// <param name="since">Seconds since the last one began.</param>
        public static float Duck(double since)
        {
            double part = since < 0 ? 0 : since < SoundTable.DuckDown ? since / SoundTable.DuckDown : since < SoundTable.DuckDown + SoundTable.DuckHold ? 1
                : Math.Max(0, 1 - (since - SoundTable.DuckDown - SoundTable.DuckHold) / SoundTable.DuckBack);
            return part <= 0 ? 1f : (float)Math.Pow(10, SoundTable.DuckBy * part / 20.0);
        }

        /// <summary>The slider of the settings that a kind of sound hangs on.</summary>
        public static SettingId SliderOf(SoundGroup group) => group switch
        {
            SoundGroup.Interface => SettingId.Interface,
            SoundGroup.Music => SettingId.Music,
            SoundGroup.Surroundings => SettingId.Surroundings,
            _ => SettingId.Effects,
        };

        /// <summary>The sounds of a move of a hero. Null for one that has none.</summary>
        public static SoundRow[] Of(HeroKind hero, Move move)
        {
            SoundMove? found = move switch
            {
                Move.BasicRight or Move.BasicLeft => hero == HeroKind.Kite ? SoundMove.KiteBasic : hero == HeroKind.Braum ? SoundMove.BraumBasic : SoundMove.Basic,
                Move.Q => hero == HeroKind.Kite ? SoundMove.KiteQ : hero == HeroKind.Braum ? SoundMove.BraumQ : SoundMove.Q,
                Move.W => hero == HeroKind.Kite ? SoundMove.KiteW : hero == HeroKind.Braum ? SoundMove.BraumW : SoundMove.W,
                Move.E => hero == HeroKind.Kite ? SoundMove.KiteE : hero == HeroKind.Braum ? SoundMove.BraumE : SoundMove.E,
                Move.R => hero == HeroKind.Kite ? SoundMove.KiteR : hero == HeroKind.Braum ? SoundMove.BraumR : SoundMove.R,
                Move.Stun => SoundMove.Stun,
                Move.Death => SoundMove.Death,
                _ => null,
            };
            return found is SoundMove rows ? SoundTable.Moves[(int)rows] : null;
        }
    }
}
