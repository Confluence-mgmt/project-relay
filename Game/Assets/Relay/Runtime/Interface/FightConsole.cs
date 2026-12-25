using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Everything about the own hero, in the middle below, where the eye is in a fight: health, the four buttons and what is wrong with him. All of it is
    /// what the server said last (docs/MUST-HOLD.md, line 3).
    /// <para>From left to right, in a whole match: a free place for his stats, the portrait with his level, health and buttons, six places for items, and
    /// gold, where the shop will be opened.</para>
    /// </summary>
    public sealed class FightConsole
    {
        private const float FlashSeconds = 0.35f;
        private const float Button = 118f, ButtonTall = 76f, Life = 34f, Level = 8f, Slot = 44f, GoldWidth = 160f, Edge = 8f, Below = 12f;
        private const float Middle = 4f * Button + 3f * Look.Gap, Tall = Life + 6f + ButtonTall + 6f + Level, Items = 3f * Slot + 2f * 6f;

        private const float Sign = 132f, SignTall = 24f;

        private const float ShortBelow = 0.66f; // at 1280 x 720 the whole line still fits

        private const float Plain = Below + Tall + 2f * Edge + 4f + SignTall;

        /// <summary>From the lower edge of the picture up to the console, for 1080 lines. The lines above it count from here.</summary>
        public static float Height { get; private set; }

        private DressedConsole dressed; // null: the plain one below
        private readonly float[] pressed = new float[AbilitySlots.Count], justReady = new float[AbilitySlots.Count];

        /// <summary>The place for the stats, left of the portrait. Nothing is drawn there until there are any.</summary>
        public const float StatsWidth = GoldWidth;

        private static readonly string[] Keys = { "Q", "W", "E", "R" };

        private readonly float[] pressedAt = { -10f, -10f, -10f, -10f }, castAt = { -10f, -10f, -10f, -10f }, readyAt = { -10f, -10f, -10f, -10f };
        private readonly bool[] wasWaiting = new bool[AbilitySlots.Count];
        private readonly KeptText[] waits = KeptText.Many(2 * AbilitySlots.Count), charges = KeptText.Many(AbilitySlots.Count), opens = KeptText.Many(AbilitySlots.Count);
        private readonly KeptText life = new KeptText(), level = new KeptText(), nextLevel = new KeptText(), gold = new KeptText(), gain = new KeptText();

        public FightConsole() => Height = Plain;

        /// <summary>From now on in the new look (docs/design/SCREEN-IN-UNITY.md). Nothing but the painting is another one.</summary>
        public void Dress(PartPen with) => dressed = new DressedConsole(with);

        /// <summary>The new look and what it shows. Null: this one is still the plain one.</summary>
        public ConsoleState Dressed => dressed?.State;

        public void Destroy()
        {
            dressed?.Destroy();
            dressed = null;
            Height = Plain;
        }

        /// <summary>For a new match.</summary>
        public void Forget()
        {
            dressed?.Forget();
            for (int i = 0; i < AbilitySlots.Count; i++)
            {
                pressedAt[i] = castAt[i] = readyAt[i] = -10f;
                wasWaiting[i] = false;
            }
        }

        /// <summary>A button was pressed. It lights up a little at once.</summary>
        public void Pressed(AbilitySlot slot) => pressedAt[(int)slot] = Time.unscaledTime;

        /// <summary>The server said that the own hero has cast.</summary>
        public void HasCast(AbilitySlot slot) => castAt[(int)slot] = Time.unscaledTime;

        /// <param name="panel">Of a whole match. In a duel there is no gold, no level and no item.</param>
        public void Draw(HudPen pen, Rect area, DuelSession session, IReadOnlyList<HeroBar> bars, MatchPanel panel)
        {
            for (int i = 0; i < session.Own.Buttons.Count; i++) Follow(session.Own.Buttons[i]);
            if (dressed != null)
            {
                DrawDressed(pen, area, session, bars, panel);
                return;
            }
            float unit = pen.Scale;
            var middle = new Rect(area.center.x - Middle * unit / 2f, area.yMax - (Below + Edge + Tall) * unit, Middle * unit, Tall * unit);
            float left = panel.IsMatch ? Tall + Look.Gap + Edge : Edge, right = panel.IsMatch ? Items + GoldWidth + 2f * Look.Gap + Edge : Edge;
            pen.DrawPlate(pen.Place(middle, -left, -Edge, left + Middle + right, Tall + 2f * Edge), Look.Ink);

            int id = session.Client.HeroId;
            DrawLife(pen, pen.Place(middle, 0f, 0f, Middle, Life), bars, id, session.Own.Shield);
            DrawSigns(pen, middle, session.Own.Effects);
            for (int i = 0; i < Keys.Length; i++)
            {
                Rect box = pen.Place(middle, i * (Button + Look.Gap), Life + 6f, Button, ButtonTall);
                if (i < session.Own.Buttons.Count) DrawButton(pen, box, session.Own.Buttons[i], HeroKit.NameOf(session.Own.Kit, (AbilitySlot)i), session.Next == (AbilitySlot)i);
                else pen.DrawHollow(box);
            }
            if (!panel.IsMatch) return;

            Rect way = pen.Place(middle, 0f, Tall - Level, Middle, Level);
            pen.Fill(way, Look.Hollow);
            pen.Fill(new Rect(way.x, way.y, way.width * panel.LevelPart, way.height), Look.Brass);
            DrawPortrait(pen, pen.Place(middle, -Look.Gap - Tall, 0f, Tall, Tall), session, id, panel);
            for (int i = 0; i < 6; i++) pen.DrawHollow(pen.Place(middle, Middle + Look.Gap + i % 3 * (Slot + 6f), (Tall - 2f * Slot - 6f) / 2f + i / 3 * (Slot + 6f), Slot, Slot));
            DrawGold(pen, pen.Place(middle, Middle + 2f * Look.Gap + Items, 0f, GoldWidth, Tall), panel);
        }

        private void DrawDressed(HudPen pen, Rect area, DuelSession session, IReadOnlyList<HeroBar> bars, MatchPanel panel)
        {
            for (int i = 0; i < AbilitySlots.Count; i++) (pressed[i], justReady[i]) = (Mathf.Max(Fading(pressedAt[i]), Fading(castAt[i])), Fading(readyAt[i]));
            dressed.Draw(area, session, bars, panel, pressed, justReady);
            float unit = pen.Scale, scale = DressedConsole.ScaleOf(area);
            Height = DressedConsole.Tall * scale / unit;
            // In words, until there are pictures for them. Over the health, where the drawing has its signs.
            float wide = session.Own.Effects.Count * (Sign + 4f) - 4f;
            DrawSigns(pen, new Rect(area.center.x + 63f * scale - wide * unit / 2f, area.yMax - Height * unit + (SignTall + 4f + Edge) * unit, 0f, 0f), session.Own.Effects);
        }

        // When it is ready again it flashes once.
        private void Follow(in SkillButton button)
        {
            int slot = (int)button.Slot;
            bool isWaiting = IsWaiting(button);
            if (wasWaiting[slot] && !isWaiting) readyAt[slot] = Time.unscaledTime;
            wasWaiting[slot] = isWaiting;
        }

        private static bool IsWaiting(in SkillButton button) => !button.IsReady && !button.IsMissing;

        private void DrawLife(HudPen pen, Rect where, IReadOnlyList<HeroBar> bars, int id, int shield)
        {
            pen.Fill(where, Look.Hollow);
            if (!HeroBar.TryFind(bars, id, out HeroBar bar)) return;
            FillLife(pen, where, bar, shield, Look.Life);
            pen.Write(where, life.Of((bar.Hp * 100_000L + bar.MaxHp) * 100_000L + shield, n => LifeLine(n)), Look.Number, Look.Parchment);
        }

        // Small ones, right on the health bar: brass for what helps him, red for what holds him.
        private static void DrawSigns(HudPen pen, Rect middle, IReadOnlyList<string> effects)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                Rect sign = pen.Place(middle, i * (Sign + 4f), -Edge - 4f - SignTall, Sign, SignTall);
                bool isGood = effects[i][0] == '+';
                pen.DrawPlate(sign, Look.Ink);
                pen.Fill(pen.Place(sign, 0f, SignTall - 3f, Sign, 3f), isGood ? Look.Brass : Look.Red);
                pen.Put(sign, effects[i], Look.Small, Look.Parchment);
            }
        }

        /// <summary>The shield comes after the HP, in white. When both are more than the bar can hold, the whole bar stands for more.</summary>
        public static void FillLife(HudPen pen, Rect frame, in HeroBar bar, int shield, Color color)
        {
            float whole = Mathf.Max(bar.MaxHp, bar.Hp + shield), part = frame.width * bar.Hp / whole;
            pen.Fill(new Rect(frame.x, frame.y, part, frame.height), color);
            if (shield > 0) pen.Fill(new Rect(frame.x + part, frame.y, frame.width * shield / whole, frame.height), Look.Shield);
        }

        private void DrawPortrait(HudPen pen, Rect where, DuelSession session, int id, MatchPanel panel)
        {
            bool isDead = panel.OwnReturn.HasValue;
            pen.DrawPlate(where, isDead ? Look.Hollow : Color.Lerp(Look.Hollow, Look.Of(DuelInput.TeamOf(session.Client)), 0.35f));
            if (session.Who.IsKnown) pen.Put(where, HeroKit.LetterOf(session.Who.HeroOf(id - EntityIds.FirstHero)), Look.Title, isDead ? Look.Quiet : Look.Parchment);
            Rect badge = pen.Place(where, Tall - 34f, Tall - 34f, 34f, 34f);
            pen.DrawPlate(badge, Look.Hollow);
            pen.Put(badge, level.Of(panel.Level, n => $"{n}"), Look.Number, Look.Brass);
        }

        private void DrawGold(HudPen pen, Rect where, MatchPanel panel)
        {
            pen.DrawPlate(where, Look.Plate);
            pen.Put(pen.Place(where, 10f, 10f, GoldWidth - 20f, 32f), gold.Of(panel.Gold, g => $"{g} gold"), Look.Number, Look.Brass, TextAnchor.MiddleLeft);
            // Both numbers in one, because the line depends on both.
            pen.Put(pen.Place(where, 10f, 42f, GoldWidth - 12f, 24f), nextLevel.Of((panel.Level * 1_000_000L + panel.LevelMissing) * (pen.Scale < ShortBelow ? -1 : 1), n => LevelLine(n)), Look.Small, Look.Quiet, TextAnchor.MiddleLeft);
            // Until the shop is there, what was just earned stands here.
            if (panel.Gain > 0) pen.Put(pen.Place(where, 10f, 74f, GoldWidth - 20f, 36f), gain.Of(panel.Gain, g => $"+{g}"), Look.Number, Look.Parchment, TextAnchor.MiddleLeft);
        }

        // By light first and by colour second, because this is seen from the corner of the eye. Ready is bright, whatever cannot be used is dark. On cooldown
        // there is one big number and a cover that sinks. A brass frame: it runs, or waits for its turn. When it is ready again it flashes once.
        private void DrawButton(HudPen pen, Rect box, in SkillButton button, string name, bool isNext)
        {
            float unit = pen.Scale;
            int slot = (int)button.Slot;
            bool isWaiting = IsWaiting(button);

            bool isUsable = button.IsReady && !button.IsHeld && !button.IsMissing, isLit = isUsable || button.IsRunning;
            Color ground = isLit ? Look.Lit : Look.Hollow;
            pen.DrawPlate(box, Color.Lerp(Color.Lerp(Color.Lerp(ground, Look.Quiet, Fading(pressedAt[slot])), Look.Brass, Fading(castAt[slot])), Look.Parchment, 0.8f * Fading(readyAt[slot])));
            if (isWaiting) pen.Fill(new Rect(box.x, box.yMax - box.height * button.WaitPart, box.width, box.height * button.WaitPart), Look.Cover);
            pen.Round(box, isNext || button.IsRunning ? Look.Brass : isLit ? Look.Quiet : Look.Plate, Look.Corner, isNext || button.IsRunning ? 3f : Look.Line);

            Color ink = isLit ? Look.Parchment : Look.Dim;
            bool hasCount = button.IsReady && button.MaxCharges > 1;
            if (!isWaiting)
            {
                pen.Put(pen.Place(box, 0f, 8f, hasCount ? Button * 0.5f : Button, 40f), Keys[slot], Look.Key, ink);
            }
            else
            {
                pen.Put(pen.Place(box, 6f, 3f, 20f, 22f), Keys[slot], Look.Small, Look.Quiet);
                pen.Put(pen.Place(box, 0f, 6f, Button, 44f), button.IsLocked ? opens[slot].Of(button.FromLevel, n => $"{n}") : Wait(waits[slot], button.WaitSeconds), Look.Key, button.IsLocked ? Look.Quiet : Look.Parchment);
            }
            // A stun, a root, death or another skill is in the way: a line through the letter, for those who see no difference in light.
            if (button.IsReady && button.IsHeld && !button.IsMissing) pen.Fill(new Rect(box.center.x - 22f * unit, box.y + 27f * unit, 44f * unit, 3f * unit), Look.Red);

            string below = isNext ? "NEXT" : button.IsMissing ? "not made yet" : button.IsLocked ? "at level" : name;
            pen.Put(pen.Place(box, 0f, ButtonTall - 24f, Button, 20f), below, Look.Caption, isNext ? Look.Brass : isLit ? Look.Parchment : Look.Quiet);

            // How many are left, and when the next one is back. While it cannot be used the big number says all.
            if (!hasCount) return;
            pen.Put(pen.Place(box, Button * 0.45f, 6f, Button * 0.5f, 24f), charges[slot].Of(button.Charges * 100L + button.MaxCharges, n => $"{n / 100}/{n % 100}"), Look.Body, ink);
            if (button.ChargeSeconds > 0)
                pen.Put(pen.Place(box, Button * 0.45f, 29f, Button * 0.5f, 20f), waits[AbilitySlots.Count + slot].Of(DuelText.Tenths(button.ChargeSeconds), n => $"next {DuelText.WaitOf(n)}"), Look.Small, Look.Quiet);
        }

        private static float Fading(float since) => 1f - Mathf.Clamp01((Time.unscaledTime - since) / FlashSeconds);

        internal static string LifeLine(long all)
        {
            long shield = all % 100_000, both = all / 100_000;
            return shield > 0 ? $"{both / 100_000} / {both % 100_000}   + {shield} shield" : $"{both / 100_000} / {both % 100_000}";
        }

        // Less than nothing: in a small window, where the letters cannot shrink with the rest. His level stands on the portrait too.
        private static string LevelLine(long both) => both < 0 ? both % 1_000_000 == 0 ? "highest level" : $"{-both % 1_000_000} to go" : both % 1_000_000 == 0 ? $"Level {both / 1_000_000}, the highest" : $"Level {both / 1_000_000}, {both % 1_000_000} to go";
        private static string Wait(KeptText kept, double seconds) => kept.Of(DuelText.Tenths(seconds), n => DuelText.WaitOf(n));
    }
}
