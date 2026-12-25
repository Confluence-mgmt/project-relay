using UnityEngine;

namespace Relay.Game
{
    public enum ButtonState { Ready, Waiting, Locked, Held, Missing }

    /// <summary>One of the four abilities, as the console shows it.</summary>
    public struct ConsoleButton
    {
        /// <summary>Null for one without a picture: then its key stands there large.</summary>
        public Part Icon;

        public ButtonState State;

        /// <summary>He is in the middle of it, or it comes next.</summary>
        public bool IsRunning;

        /// <summary>The share of its cooldown that is left, and the seconds.</summary>
        public float WaitPart;
        public string Wait;

        /// <summary>"Level 6", for one that is locked.</summary>
        public string Opens;

        public int Charges, MaxCharges;

        /// <summary>From 1 down to 0: he has just pressed it, or it has just become ready.</summary>
        public float Pressed, JustReady;
    }

    /// <summary>One of his six items.</summary>
    public struct ConsoleItem
    {
        public Part Icon;
        public float WaitPart;
        public string Wait, Count;
    }

    /// <summary>Something that helps or holds him for a while.</summary>
    public struct ConsoleSign
    {
        public Part Icon;
        public float TimePart;
        public string Text;
        public bool IsGood;
    }

    /// <summary>All that the console shows. Whoever fills it keeps it and its texts from frame to frame, so that nothing is made anew.</summary>
    public sealed class ConsoleState
    {
        public const int Stats = 8, Items = 6, MostSigns = 8;

        public readonly string[] StatTexts = new string[Stats];

        /// <summary>More than he has by his level alone. Green.</summary>
        public readonly bool[] IsStatUp = new bool[Stats];

        public readonly ConsoleButton[] Buttons = new ConsoleButton[4];
        public readonly ConsoleItem[] Bag = new ConsoleItem[Items];
        public readonly ConsoleSign[] Signs = new ConsoleSign[MostSigns];
        public int SignCount;

        /// <summary>What is written on them. Another one when the player has put his ability elsewhere.</summary>
        public readonly string[] Keys = { "Q", "W", "E", "R" };

        public string ShopKey = "P", HomeKey = "B";

        /// <summary>He can go home. Not in a duel.</summary>
        public bool IsHomeShown = true;

        public Part Portrait, Spec;

        /// <summary>For a hero without a portrait.</summary>
        public string Letter;

        public bool IsDead;
        /// <summary>All of them null when there is nothing to say. Without gold there is no shop either.</summary>
        public string Level, SpecCount, Life, Regen, LayerText, Gold;
        public float LevelPart, Hp, MaxHp, WasHp, Shield;
        public int Layers, MostLayers;
    }

    /// <summary>
    /// The console in the middle below, drawn as docs/design/SCREEN.md has it. It decides nothing: what is in <see cref="ConsoleState"/> is shown. The places are
    /// those of the drawing, on a window of 1920 to 1080.
    /// </summary>
    public sealed class ConsolePainter
    {
        private const float Left = 500f, Top = 856f, Wide = 920f, High = 224f;
        private static readonly string[] Numbers = { "1", "2", "3", "4", "5", "6" };
        private static readonly string[] StatSigns = { "sign-ad", "sign-ap", "sign-armor", "sign-mr", "sign-as", "sign-haste", "sign-crit", "sign-move" };

        private static readonly Lettering Small11 = new Lettering(Face.Strong, 11), Small12 = new Lettering(Face.Strong, 12), Small13 = new Lettering(Face.Strong, 13), Thin13 = new Lettering(Face.Text, 13);
        private static readonly Lettering Text15 = new Lettering(Face.Strong, 15), Text16 = new Lettering(Face.Strong, 16), Text17 = new Lettering(Face.Strong, 17), Text18 = new Lettering(Face.Strong, 18);
        private static readonly Lettering Text19 = new Lettering(Face.Strong, 19), Text20 = new Lettering(Face.Strong, 20), Text30 = new Lettering(Face.Strong, 30), Key70 = new Lettering(Face.Strong, 34), Letter = new Lettering(Face.Display, 80);

        private static readonly Color White = new Color(1f, 1f, 1f), Parchment = Hex(0xF2E8CF), Better = Hex(0x96E878), Count = Hex(0xFFE296), Seconds = Hex(0xFFF6E4), KeyLit = Hex(0xFFE2A0), KeyOff = Hex(0x96928A);
        private static readonly Color Life = Hex(0x42B03E), LayerFull = Hex(0xE8A83C), LayerEmpty = Hex(0x1E2026), Gold = Hex(0xFFE078), Ready = new Color(1f, 0.59f, 0.16f, 0.85f), Way = Hex(0xFFAA3E), ItemNumber = Hex(0xFFDEA0), NoItem = Hex(0x6E6C68);
        private static readonly Color Charge = Hex(0x78D6FF), NoCharge = Hex(0x181A20), Good = Hex(0xFFC45A), Bad = Hex(0xFF543C), Bed = Hex(0x0A0B0F);

        private readonly Part console, slot70, slot70Off, slot44, slot46, ringGood, ringBad, badge, badgeSmall, keyLit, keyOff, buttonGold, buttonSteel, coin, locked, home;
        private readonly Part[] stats = new Part[ConsoleState.Stats];
        private PartPen pen;
        private Rect whole;

        public ConsolePainter(PartBook book)
        {
            (console, slot70, slot70Off, slot44, slot46) = (book.Of("console"), book.Of("slot-70-brass"), book.Of("slot-70-steel"), book.Of("slot-44-steel"), book.Of("slot-46-steel"));
            (ringGood, ringBad, badge, badgeSmall) = (book.Of("ring-32-brass"), book.Of("ring-32-ember"), book.Of("badge-17-brass"), book.Of("badge-9-brass"));
            (keyLit, keyOff, buttonGold, buttonSteel) = (book.Of("key-lit"), book.Of("key-off"), book.Of("button-ember"), book.Of("button-steel"));
            (coin, locked, home) = (book.Of("coin"), book.Of("sign-lock"), book.Of("sign-home"));
            for (int i = 0; i < stats.Length; i++) stats[i] = book.Of(StatSigns[i]);
        }

        /// <param name="area">The part of the window that shows the game. The console stands in the middle of its lower edge.</param>
        public void Draw(PartPen with, Rect area, ConsoleState state)
        {
            pen = with;
            float one = pen.Scale;
            // So that a place in the drawing is a place here.
            whole = new Rect(area.center.x - 960f * one, area.yMax - 1080f * one, 1920f * one, 1080f * one);
            pen.Draw(console, At(Left, Top, Wide, High), White);
            DrawPortrait(state);
            for (int i = 0; i < ConsoleState.Stats; i++)
            {
                float x = 547f + 66f * (i % 2), y = 972f + 24f * (i / 2);
                if (state.StatTexts[i] == null) continue;
                pen.Draw(stats[i], At(x, y + 2f, 15f, 15f), White);
                Write(x + 21f, y, 48f, 19f, state.StatTexts[i], Text15, state.IsStatUp[i] ? Better : Parchment, TextAnchor.MiddleLeft, 1f);
            }
            if (state.Spec != null)
            {
                pen.Icon(state.Spec, At(842f, 932f, 44f, 44f), new IconLook { Cut = 5f, IsInlaid = true }, White);
                pen.Draw(slot44, At(842f, 932f, 44f, 44f), White);
                if (state.SpecCount != null) Write(842f, 960f, 45f, 20f, state.SpecCount, Text16, Count, TextAnchor.MiddleRight);
            }
            for (int i = 0; i < 4; i++) DrawButton(899f + 77f * i, state.Keys[i], state.Buttons[i]);
            DrawLife(state);
            for (int i = 0; i < ConsoleState.Items; i++) DrawItem(1231f + 54f * (i % 3), 930f + 54f * (i / 3), i, state.Bag[i]);
            DrawGold(state);
            for (int i = 0; i < state.SignCount; i++) DrawSign(846f + 46f * i, state.Signs[i]);
        }

        private Rect At(float x, float y, float wide, float high) => pen.Place(whole, x, y, wide, high);

        private void Write(float x, float y, float wide, float high, string what, Lettering how, Color ink, TextAnchor side = TextAnchor.MiddleCenter, float edge = 2f) => pen.Write(At(x, y, wide, high), what, how, ink, side, edge);

        private void DrawPortrait(ConsoleState state)
        {
            Rect face = At(692f, 944f, 116f, 116f);
            pen.Ring(face.center, 68f, 63.4f, state.LevelPart, Way);
            pen.Round(face, Bed, 58f);
            if (state.Portrait != null) pen.Icon(state.Portrait, face, new IconLook { IsRound = true, IsInlaid = true, Grey = state.IsDead ? 1f : 0f, Dark = state.IsDead ? 0.45f : 0f }, White);
            else if (state.Letter != null) Write(692f, 944f, 116f, 116f, state.Letter, Letter, state.IsDead ? KeyOff : Parchment);
            pen.Ring(face.center, 60f, 57f, 1f, new Color(0f, 0f, 0f, 0.6f));
            if (state.Level == null) return;
            pen.Draw(badge, At(733f, 1051f, 34f, 34f), White);
            Write(733f, 1051f, 34f, 34f, state.Level, Text19, Hex(0xFFECC4), edge: 1f);
        }

        // Light first and colour second, because this is seen from the corner of the eye: whatever cannot be used is dark.
        private void DrawButton(float x, string key, in ConsoleButton button)
        {
            Rect box = At(x, 914f, 70f, 70f);
            bool isLit = button.State == ButtonState.Ready || button.IsRunning, isWaiting = button.State == ButtonState.Waiting;
            if (isLit && (button.IsRunning || button.JustReady > 0f)) pen.Glow(box, new Color(Ready.r, Ready.g, Ready.b, button.IsRunning ? 0.9f : 0.9f * button.JustReady), -7f, 6f);
            pen.Round(box, Bed, -7f);
            if (button.Icon != null)
            {
                bool isOff = button.State == ButtonState.Locked || button.State == ButtonState.Missing;
                pen.Icon(button.Icon, box, new IconLook
                {
                    Cut = 7f, IsInlaid = true, Wait = isWaiting ? Mathf.Max(0.001f, button.WaitPart) : 0f, Grey = isOff ? 0.95f : isWaiting ? 0.3f : button.State == ButtonState.Held ? 0.6f : 0f,
                    Dark = isOff ? 0.66f : button.State == ButtonState.Held ? 0.5f : 0f,
                }, White);
            }
            else Write(x, 914f, 70f, 70f, key, Key70, isLit ? Parchment : KeyOff);
            if (button.Pressed > 0f) pen.Round(box, new Color(1f, 1f, 1f, 0.25f * button.Pressed), -7f);
            pen.Draw(button.State == ButtonState.Locked || button.State == ButtonState.Missing ? slot70Off : slot70, box, White);

            if (isWaiting && button.Wait != null) Write(x, 913f, 70f, 70f, button.Wait, Text30, Seconds, edge: 3f);
            if (button.State == ButtonState.Locked)
            {
                pen.Draw(locked, At(x + 23f, 936f, 24f, 24f), White);
                if (button.Opens != null) Write(x - 4f, 962f, 78f, 20f, button.Opens, Small13, Hex(0xDED6C4));
            }
            // For those who see no difference in light: a line right across what cannot be used now.
            if (button.State == ButtonState.Held) pen.Fill(At(x + 13f, 947f, 44f, 3f), Bad);

            bool isKeyLit = button.State != ButtonState.Locked && button.State != ButtonState.Missing;
            pen.Draw(isKeyLit ? keyLit : keyOff, At(x - 6f, 971f, 21f, 21f), White);
            Write(x - 6f, 971f, 21f, 21f, key, Text15, isKeyLit ? KeyLit : KeyOff, edge: 1f);
            for (int i = 0; i < button.MaxCharges && button.MaxCharges > 1; i++)
            {
                Rect place = At(x + 47f - 18f * i, 968f, 18f, 18f);
                pen.Draw(badgeSmall, place, White);
                pen.Round(At(x + 51f - 18f * i, 972f, 10f, 10f), button.MaxCharges - 1 - i < button.Charges ? Charge : NoCharge, 5f);
            }
        }

        private void DrawLife(ConsoleState state)
        {
            pen.Bar(At(843f, 1002f, 360f, 26f), state.Hp, state.WasHp, state.Shield, state.MaxHp, 100f, state.IsDead ? KeyOff : Life);
            if (state.Life != null) Write(843f, 1002f, 360f, 26f, state.Life, Text18, Hex(0xFFFFF6));
            if (state.Regen != null) Write(1120f, 1002f, 78f, 26f, state.Regen, Thin13, Hex(0xCEECBE), TextAnchor.MiddleRight);
            if (state.MostLayers <= 0) return;
            float wide = (360f - 3f * (state.MostLayers - 1)) / state.MostLayers;
            for (int i = 0; i < state.MostLayers; i++)
            {
                Color ink = i < state.Layers ? LayerFull : LayerEmpty;
                pen.Fill(At(843f + i * (wide + 3f), 1033f, wide, 14f), new Color(Mathf.Min(1f, ink.r * 1.2f), Mathf.Min(1f, ink.g * 1.2f), Mathf.Min(1f, ink.b * 1.2f)), new Color(ink.r * 0.7f, ink.g * 0.7f, ink.b * 0.7f));
            }
            if (state.LayerText != null) Write(843f, 1033f, 360f, 14f, state.LayerText, Small12, Hex(0xFFF6DE));
        }

        private void DrawItem(float x, float y, int slot, in ConsoleItem item)
        {
            Rect box = At(x, y, 46f, 46f);
            pen.Round(box, Bed, -5f);
            if (item.Icon != null) pen.Icon(item.Icon, box, new IconLook { Cut = 5f, IsInlaid = true, Wait = item.WaitPart, Grey = item.WaitPart > 0f ? 0.3f : 0f }, White);
            pen.Draw(slot46, box, White);
            Write(x + 2f, y, 20f, 16f, Numbers[slot], Small12, item.Icon != null ? ItemNumber : NoItem, TextAnchor.MiddleLeft);
            if (item.Wait != null) Write(x, y, 46f, 46f, item.Wait, Text19, Seconds, edge: 3f);
            if (item.Count != null) Write(x, y + 30f, 44f, 17f, item.Count, Small13, Hex(0xFFF0C8), TextAnchor.MiddleRight);
        }

        private void DrawGold(ConsoleState state)
        {
            if (state.Gold != null)
            {
                pen.Draw(buttonGold, At(1231f, 1040f, 110f, 32f), White);
                pen.Draw(coin, At(1237f, 1044f, 24f, 24f), White);
                Write(1264f, 1040f, 60f, 32f, state.Gold, Text20, Gold, TextAnchor.MiddleLeft);
                Write(1315f, 1041f, 20f, 32f, state.ShopKey, Small13, Hex(0xFFECC8), TextAnchor.MiddleRight, 1f);
            }
            if (!state.IsHomeShown) return;
            pen.Draw(buttonSteel, At(1351f, 1040f, 38f, 32f), White);
            pen.Draw(home, At(1360f, 1046f, 20f, 20f), White);
            Write(1368f, 1060f, 20f, 13f, state.HomeKey, Small11, Parchment, TextAnchor.MiddleRight, 1f);
        }

        private void DrawSign(float x, in ConsoleSign sign)
        {
            Rect face = At(x - 2f, 860f, 32f, 32f);
            pen.Round(face, Bed, 16f);
            if (sign.Icon != null) pen.Icon(sign.Icon, face, new IconLook { IsRound = true, IsInlaid = true }, White);
            pen.Draw(sign.IsGood ? ringGood : ringBad, face, White);
            pen.Ring(face.center, 19.6f, 17.4f, sign.TimePart, sign.IsGood ? Good : Bad);
            if (sign.Text != null) Write(x - 10f, 881f, 40f, 20f, sign.Text, Text17, Hex(0xFFF6E2), TextAnchor.MiddleRight, 3f);
        }

        private static Color Hex(int rgb) => new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
    }
}
