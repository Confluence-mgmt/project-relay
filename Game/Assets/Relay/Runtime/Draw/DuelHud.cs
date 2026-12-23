using System;
using System.Collections.Generic;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using OwnHero = Relay.Client.OwnHero; // the bots have one too

namespace Relay.Game
{
    /// <summary>
    /// The writing and the bars on top of the picture. HP comes from <see cref="HeroBar"/> only, and cooldowns, charges and shields
    /// from <see cref="OwnPanel"/> only: both hold what the server said and nothing else.
    /// </summary>
    public sealed class DuelHud
    {
        private const float MessageSeconds = 1.8f, FlashSeconds = 0.35f;
        private const float BarAboveMetres = 2.75f;

        private const string DuelKeys = "Right click: move or attack    S: stop    H: hold    Q W E R: cast toward the cursor", MatchKeys = DuelKeys + "    B: go home";

        private static readonly string[] Keys = { "Q", "W", "E", "R" };
        private static readonly string[] Names = { "Hundred Fists", "Perfect Counter", "Phantom Step", "Dragon Kick" };

        private readonly float[] pressedAt = { -10f, -10f, -10f, -10f };
        private readonly float[] castAt = { -10f, -10f, -10f, -10f };
        private string message = "";
        private float messageUntil = -10f;
        private float scale = 1f;

        // What does not change is not written again on every frame.
        private readonly KeptText[] names = KeptText.Many(WorldState.SeatCount), waits = KeptText.Many(2 * AbilitySlots.Count), charges = KeptText.Many(AbilitySlots.Count);
        private readonly KeptText top = new KeptText(), life = new KeptText();
        private string corrections;
        private OwnHero correctedOwn;
        private int correctedCount = -1, correctedFaults;

        /// <summary>For whatever else is written on this picture.</summary>
        public HudPen Pen { get; } = new HudPen();

        /// <summary>For a new match: nothing that was said or pressed before is shown any more.</summary>
        public void Forget()
        {
            message = "";
            messageUntil = -10f;
            for (int i = 0; i < pressedAt.Length; i++) pressedAt[i] = castAt[i] = -10f;
        }

        public void Say(string line, float seconds = MessageSeconds)
        {
            message = line;
            messageUntil = Time.unscaledTime + seconds;
        }

        /// <summary>A button was pressed. It lights up a little at once.</summary>
        public void Pressed(AbilitySlot slot) => pressedAt[(int)slot] = Time.unscaledTime;

        /// <summary>The server said that the own hero has cast.</summary>
        public void HasCast(AbilitySlot slot) => castAt[(int)slot] = Time.unscaledTime;

        /// <summary>One big line and one below it, for when there is no match.</summary>
        public void DrawTitle(Camera view, string title, string line)
        {
            if (!Prepare(view)) return;
            Panel(view, title, Color.white, line);
        }

        public void Draw(Camera view, DuelSession session, IReadOnlyList<HeroPose> poses, IReadOnlyList<HeroBar> bars, IReadOnlyList<UnitPose> units)
        {
            if (!Prepare(view)) return;
            MatchClient client = session.Client;
            Team own = DuelInput.TeamOf(client);
            Rect area = Area(view);

            for (int i = 0; i < poses.Count; i++)
                if (HeroBar.TryFind(bars, poses[i].EntityId, out var bar) && bar.Hp > 0)
                    DrawWorldBar(view, poses[i], bar, bar.EntityId == client.HeroId, bar.EntityId == client.HeroId ? session.Own.Shield : 0, session.Clock.Now);
            for (int i = 0; i < session.Casts.Notes.Count; i++) DrawNote(view, session.Casts.Notes[i], poses, units, session.Picture.Now);

            var line1 = new Rect(area.center.x - 330 * scale, area.y + 8 * scale, 660 * scale, 34 * scale);
            Fill(line1, new Color(0f, 0f, 0f, 0.55f));
            bool isRunning = client.Status == ClientStatus.Playing && client.State.Newest.Tick > 0;
            Write(line1, isRunning ? top.Of(client.State.Newest.Tick / Simulation.TicksPerSecond * 10L + (int)own, n => TopLine(n)) : $"You are {DuelText.NameOf(own)}   |   {DuelText.Status(session)}", 20, Color.white);

            if (Corrections(session) is string corrected)
                Write(new Rect(line1.x, line1.yMax + 2 * scale, line1.width, 20 * scale), corrected, 14, Palette.Pale);

            DrawButtons(area, session, bars);
            if (Time.unscaledTime < messageUntil)
            {
                var line = new Rect(area.x, area.yMax - 226 * scale, area.width, 34 * scale);
                Write(line, message, 24, Palette.Gold);
            }
            if (client.State.Result is FinishMessage result)
            {
                Color color = result.Outcome == MatchOutcome.BlueWins ? Palette.Blue : result.Outcome == MatchOutcome.RedWins ? Palette.Red : Color.white;
                Panel(view, DuelText.Winner(result), Color.Lerp(color, Color.white, 0.3f), DuelText.Ending(result, own) + "\nPress Enter to play again");
            }
        }

        private void DrawWorldBar(Camera view, in HeroPose hero, in HeroBar bar, bool isOwn, int shield, double now)
        {
            Vector2 at = OnScreen(view, hero.Position, BarAboveMetres);
            float width = 96 * scale, height = 13 * scale;
            var frame = new Rect(at.x - width / 2, at.y - height, width, height);
            Fill(new Rect(frame.x - 2, frame.y - 2, frame.width + 4, frame.height + 4), isOwn ? Color.white : Color.black);
            Fill(frame, new Color(0.12f, 0.12f, 0.12f));
            FillLife(frame, bar, shield, Color.Lerp(Palette.Of(bar.Team), Color.white, 0.2f));
            if (bar.RecallStartTick is int start)
            {
                var way = new Rect(frame.x, frame.yMax + 5 * scale, frame.width, 7 * scale);
                Fill(new Rect(way.x - 2, way.y - 2, way.width + 4, way.height + 4), Color.black);
                Fill(new Rect(way.x, way.y, way.width * RecallShow.PartOf(start, now), way.height), Palette.Recall);
            }
            Write(new Rect(at.x - width, frame.y - 24 * scale, 2 * width, 22 * scale), names[bar.EntityId - EntityIds.FirstHero].Of(bar.Hp * 100L + bar.EntityId * 10 + (isOwn ? 1 : 0), n => NameLine(n)), 17, Color.white);
        }

        // The shield comes after the HP, in white. When both are more than the bar can hold, the whole bar stands for more.
        private void FillLife(Rect frame, in HeroBar bar, int shield, Color color)
        {
            float whole = Mathf.Max(bar.MaxHp, bar.Hp + shield), life = frame.width * bar.Hp / whole;
            Fill(new Rect(frame.x, frame.y, life, frame.height), color);
            if (shield > 0) Fill(new Rect(frame.x + life, frame.y, frame.width * shield / whole, frame.height), new Color(0.88f, 0.92f, 1f));
        }

        private void DrawNote(Camera view, in NoteShow note, IReadOnlyList<HeroPose> poses, IReadOnlyList<UnitPose> units, double now)
        {
            MapPoint place;
            float above = BarAboveMetres;
            if (Interpolation.TryFind(poses, note.TargetId, out var hero)) place = hero.Position;
            else if (DrawnUnits.TryFind(units, note.TargetId, out var unit)) (place, above) = (unit.Position, unit.Height + 0.4f);
            else return;
            float age = Mathf.Clamp01((float)(now - note.Tick) / CastBook.NoteTicks);
            Vector2 at = OnScreen(view, place, above + 0.9f + 1.4f * age);
            Color color = note.Kind == NoteKind.Blocked ? Palette.Gold : note.Kind == NoteKind.Damage || note.Kind == NoteKind.Executed ? Color.white : Palette.Pale;
            // Beside each other, so a blocked hit and a status can both be read.
            float aside = note.Kind == NoteKind.Status ? 70 * scale : note.Kind == NoteKind.Shield ? -70 * scale : 0f;
            Write(new Rect(at.x - 150 * scale + aside, at.y - 15 * scale, 300 * scale, 30 * scale), note.Text,
                note.Kind == NoteKind.Damage ? 24 : 26, Palette.Faint(color, 1.4f - 1.4f * age));
        }

        private void DrawButtons(Rect area, DuelSession session, IReadOnlyList<HeroBar> bars)
        {
            float size = 118 * scale, gap = 8 * scale, tall = 74 * scale;
            float left = area.center.x - (4 * size + 3 * gap) / 2, y = area.yMax - tall - 38 * scale;
            for (int i = 0; i < Keys.Length; i++)
            {
                var box = new Rect(left + i * (size + gap), y, size, tall);
                float cast = 1f - Mathf.Clamp01((Time.unscaledTime - castAt[i]) / FlashSeconds);
                float press = 1f - Mathf.Clamp01((Time.unscaledTime - pressedAt[i]) / FlashSeconds);
                if (i < session.Own.Buttons.Count) DrawButton(box, session.Own.Buttons[i], session.Next == (AbilitySlot)i, press, cast);
                else Fill(box, new Color(0f, 0f, 0f, 0.65f));
            }

            var hp = new Rect(left, y - 34 * scale, 4 * size + 3 * gap, 24 * scale);
            Fill(hp, new Color(0f, 0f, 0f, 0.65f));
            if (HeroBar.TryFind(bars, session.Client.HeroId, out var bar))
            {
                int shield = session.Own.Shield;
                FillLife(hp, bar, shield, new Color(0.2f, 0.65f, 0.25f));
                Write(hp, life.Of((bar.Hp * 100_000L + bar.MaxHp) * 100_000L + shield, n => LifeLine(n)), 18, Color.white);
            }
            if (session.Own.Effects.Count > 0)
                Write(new Rect(area.x, hp.y - 32 * scale, area.width, 28 * scale), string.Join("     ", session.Own.Effects), 22, Palette.Gold);
            Write(new Rect(area.x, area.yMax - 32 * scale, area.width, 26 * scale),
                session.Client.State.Newest?.Match == null ? DuelKeys : MatchKeys, 16, Color.white);
        }

        // Ready is bright. On cooldown it is dark, with a big number and a cover that sinks. A gold frame means: waits for its turn.
        private void DrawButton(Rect box, in SkillButton button, bool isWaiting, float press, float cast)
        {
            int slot = (int)button.Slot;
            bool isUsable = button.IsReady && !button.IsHeld;
            float edge = 3 * scale;
            Color frame = isWaiting || button.IsRunning ? Palette.Gold : isUsable ? new Color(0.55f, 0.8f, 1f) : new Color(0.2f, 0.2f, 0.22f);
            Fill(new Rect(box.x - edge, box.y - edge, box.width + 2 * edge, box.height + 2 * edge), frame);
            Color ground = isUsable || button.IsRunning ? new Color(0.13f, 0.24f, 0.36f) : new Color(0.1f, 0.1f, 0.12f);
            Fill(box, Color.Lerp(Color.Lerp(ground, new Color(0.4f, 0.42f, 0.5f), press), Palette.Gold, cast));
            if (!button.IsReady) Fill(new Rect(box.x, box.y, box.width, box.height * button.WaitPart), new Color(0f, 0f, 0f, 0.55f));

            Color letter = isUsable || button.IsRunning ? Color.white : new Color(0.6f, 0.6f, 0.62f);
            bool hasCount = button.IsReady && button.MaxCharges > 1;
            if (button.IsReady)
            {
                Write(new Rect(box.x, box.y + 8 * scale, hasCount ? box.width * 0.45f : box.width, 36 * scale), Keys[slot], 30, letter);
            }
            else
            {
                Write(new Rect(box.x + 5 * scale, box.y + 2 * scale, 24 * scale, 24 * scale), Keys[slot], 17, letter);
                Write(new Rect(box.x + 14 * scale, box.y + 6 * scale, box.width - 14 * scale, 42 * scale), Wait(waits[slot], button.WaitSeconds), 34, button.IsLocked ? Palette.Pale : Color.white);
            }
            string below = isWaiting ? "NEXT" : button.IsLocked ? "not open yet" : Names[slot];
            Write(new Rect(box.x, box.yMax - 24 * scale, box.width, 20 * scale), below, 14, isWaiting ? Palette.Gold : Palette.Pale);

            // How many are left, and when the next one is back. While it cannot be used the big number says all.
            if (!hasCount) return;
            var right = new Rect(box.x + box.width * 0.42f, box.y + 5 * scale, box.width * 0.55f, 24 * scale);
            Write(right, charges[slot].Of(button.Charges * 100L + button.MaxCharges, n => ChargeLine(n)), 20, letter);
            if (button.ChargeSeconds > 0)
                Write(new Rect(right.x, right.y + 23 * scale, right.width, 18 * scale), waits[AbilitySlots.Count + slot].Of(Tenths(button.ChargeSeconds), n => NextLine(n)), 13, Palette.Pale);
        }

        private void Panel(Camera view, string title, Color color, string lines)
        {
            Rect area = Area(view);
            var panel = new Rect(area.center.x - 380 * scale, area.center.y - 330 * scale, 760 * scale, 190 * scale);
            Fill(panel, new Color(0f, 0f, 0f, 0.75f));
            Write(new Rect(panel.x, panel.y + 12 * scale, panel.width, 80 * scale), title, 56, color);
            Write(new Rect(panel.x, panel.y + 95 * scale, panel.width, 85 * scale), lines, 24, Color.white);
        }

        private string Corrections(DuelSession session)
        {
            OwnHero own = session.Client.Own;
            if (own == null || !own.IsKnown) return null;
            if (own == correctedOwn && own.Corrections == correctedCount && own.Faults == correctedFaults) return corrections;
            (correctedOwn, correctedCount, correctedFaults) = (own, own.Corrections, own.Faults);
            return corrections = DuelText.Corrections(session);
        }

        private static string TopLine(long both) => $"You are {DuelText.NameOf((Team)(both % 10))}   |   Connected   {MatchText.Clock(both / 10 * Simulation.TicksPerSecond)}";

        private static string NameLine(long all)
        {
            int id = (int)(all % 100 / 10);
            return $"{DuelText.NameOf(id, id <= WorldState.SeatCount / 2 ? Team.Blue : Team.Red, all % 10 == 1)}  {all / 100}";
        }

        private static string LifeLine(long all)
        {
            long shield = all % 100_000, both = all / 100_000;
            return shield > 0 ? $"{both / 100_000} / {both % 100_000}   + {shield} shield" : $"{both / 100_000} / {both % 100_000}";
        }

        private static string ChargeLine(long both) => $"{both / 100}/{both % 100}";
        private static string WaitLine(long tenths) => DuelText.Wait(tenths / 10.0);
        private static string NextLine(long tenths) => $"next {WaitLine(tenths)}";
        private static string Wait(KeptText kept, double seconds) => kept.Of(Tenths(seconds), n => WaitLine(n));

        // Rounded up, as DuelText.Wait does it.
        private static long Tenths(double seconds) => (long)Math.Ceiling(Math.Max(0, seconds) * 10 - 1e-6);

        private bool Prepare(Camera view)
        {
            if (!Pen.Prepare(view)) return false;
            scale = Pen.Scale;
            return true;
        }

        private void Write(Rect where, string what, int size, Color color) => Pen.Write(where, what, size, color);

        private void Fill(Rect where, Color color) => Pen.Fill(where, color);

        private static Rect Area(Camera view) => HudPen.Area(view);

        private static Vector2 OnScreen(Camera view, MapPoint map, float height) => HudPen.OnScreen(view, map, height);
    }
}
