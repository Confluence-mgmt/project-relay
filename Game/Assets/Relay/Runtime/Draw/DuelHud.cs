using System.Collections.Generic;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using OwnHero = Relay.Client.OwnHero; // the bots have one too

namespace Relay.Game
{
    /// <summary>
    /// The bars over the heroes, what is said to the player, and the <see cref="FightConsole"/>. HP comes from <see cref="HeroBar"/> only, and cooldowns,
    /// charges and shields from <see cref="OwnPanel"/> only: both hold what the server said and nothing else.
    /// </summary>
    public sealed class DuelHud
    {
        private const float MessageSeconds = 1.8f;
        private const float BarAboveMetres = 2.75f;
        private const int HintTicks = 60 * Simulation.TicksPerSecond, FadeTicks = 4 * Simulation.TicksPerSecond;

        private const string DuelKeys = "Right click: move or attack    S: stop    H: hold    Q W E R: cast toward the cursor", MatchKeys = DuelKeys + "    B: go home    Tab: all six";

        private string message = "";
        private float messageUntil = -10f;
        private float scale = 1f;

        // What does not change is not written again on every frame.
        private readonly KeptText[] names = KeptText.Many(WorldState.SeatCount);
        private readonly ShortText[] shortNames = ShortText.Many(WorldState.SeatCount);
        private string corrections;
        private OwnHero correctedOwn;
        private int correctedCount = -1, correctedFaults;

        /// <summary>For whatever else is written on this picture.</summary>
        public HudPen Pen { get; } = new HudPen();

        public FightConsole Console { get; } = new FightConsole();

        /// <summary>For a new match: nothing that was said or pressed before is shown any more.</summary>
        public void Forget()
        {
            message = "";
            messageUntil = -10f;
            Console.Forget();
        }

        public void Say(string line, float seconds = MessageSeconds)
        {
            message = line;
            messageUntil = Time.unscaledTime + seconds;
        }

        /// <summary>For when there is no match: the whole picture, one big line and one below it.</summary>
        public void DrawTitle(Camera view, string title, string line)
        {
            if (!Pen.Prepare(view)) return;
            scale = Pen.Scale;
            Rect area = HudPen.Area(view);
            Pen.Fill(area, Look.Ink);
            Pen.Put(new Rect(area.x, area.center.y - 120f * scale, area.width, 130f * scale), title, Look.Title, Look.Brass);
            Pen.Put(new Rect(area.x, area.center.y + 30f * scale, area.width, 60f * scale), line, Look.Body, Look.Parchment);
        }

        /// <param name="isTesting">Also how well the own hero was guessed. Nobody who plays wants to read that.</param>
        public void Draw(Camera view, DuelSession session, IReadOnlyList<HeroPose> poses, IReadOnlyList<HeroBar> bars, IReadOnlyList<UnitPose> units, MatchPanel panel, bool isTesting)
        {
            if (!Pen.PrepareFight(view)) return;
            scale = Pen.Scale;
            MatchClient client = session.Client;
            Rect area = HudPen.Area(view);

            for (int i = 0; i < poses.Count; i++)
                if (HeroBar.TryFind(bars, poses[i].EntityId, out var bar) && bar.Hp > 0)
                    DrawWorldBar(view, poses[i], bar, bar.EntityId == client.HeroId, bar.EntityId == client.HeroId ? session.Own.Shield : 0, session.Clock.Now, session.Who);
            for (int i = 0; i < session.Casts.Notes.Count; i++) DrawNote(view, session.Casts.Notes[i], poses, units, session.Picture.Now);

            Console.Draw(Pen, area, session, bars, panel);

            // One quiet line over the console: what is said to him, and in the first minute how to play.
            bool isRunning = client.Status == ClientStatus.Playing && client.State.Newest.Tick > 0;
            if (!isRunning) Pen.Write(Above(area, 4f, 28f), DuelText.Status(session), Look.Body, Look.Parchment);
            else if (Time.unscaledTime < messageUntil) Pen.Write(Above(area, 4f, 28f), message, Look.Body, Look.Parchment);
            else if (client.State.Newest.Tick < HintTicks) Pen.Write(Above(area, 4f, 28f), panel.IsMatch ? MatchKeys : DuelKeys, Look.Body, Palette.Faint(Look.Parchment, (HintTicks - client.State.Newest.Tick) / (float)FadeTicks));

            if (isTesting && Corrections(session) is string corrected)
                Pen.Write(new Rect(area.x + 16f * scale, area.yMax - 30f * scale, 500f * scale, 20f * scale), corrected, Look.Small, Look.Parchment, TextAnchor.MiddleLeft);
        }

        /// <summary>A line right above the console, so much further up. It must stay below the 6 m around the own hero.</summary>
        public Rect Above(Rect area, float up, float tall)
        {
            float half = Mathf.Min(Console.Centre - area.x, area.xMax - Console.Centre) - Look.Room;
            return new Rect(Console.Centre - half, area.yMax - (FightConsole.Height + up + tall) * Pen.Scale, 2f * half, tall * Pen.Scale);
        }

        private void DrawWorldBar(Camera view, in HeroPose hero, in HeroBar bar, bool isOwn, int shield, double now, WhoIsWho who)
        {
            Vector2 at = HudPen.OnScreen(view, hero.Position, BarAboveMetres);
            float width = 96 * scale, height = 13 * scale;
            var frame = new Rect(at.x - width / 2, at.y - height, width, height);
            Pen.Fill(new Rect(frame.x - 2, frame.y - 2, frame.width + 4, frame.height + 4), isOwn ? Look.Brass : Look.Hollow);
            Pen.Fill(frame, Look.Hollow);
            FightConsole.FillLife(Pen, frame, bar, shield, isOwn ? Look.Life : Look.Of(bar.Team));
            if (bar.RecallStartTick is int start)
            {
                var way = new Rect(frame.x, frame.yMax + 5 * scale, frame.width, 7 * scale);
                Pen.Fill(new Rect(way.x - 2, way.y - 2, way.width + 4, way.height + 4), Look.Hollow);
                Pen.Fill(new Rect(way.x, way.y, way.width * RecallShow.PartOf(start, now), way.height), Palette.Recall);
            }
            int seat = bar.EntityId - EntityIds.FirstHero;
            Pen.Write(new Rect(at.x - 130 * scale, frame.y - 24 * scale, 260 * scale, 22 * scale), names[seat].Of(bar.Hp, shortNames[seat].Of(Pen, who.NameOf(bar.EntityId), Look.Body, 200f), (hp, name) => $"{name}  {hp}"), Look.Body, Look.Parchment);
        }

        private void DrawNote(Camera view, in NoteShow note, IReadOnlyList<HeroPose> poses, IReadOnlyList<UnitPose> units, double now)
        {
            MapPoint place;
            float above = BarAboveMetres;
            if (Interpolation.TryFind(poses, note.TargetId, out var hero)) place = hero.Position;
            else if (DrawnUnits.TryFind(units, note.TargetId, out var unit)) (place, above) = (unit.Position, unit.Height + 0.4f);
            else return;
            float age = Mathf.Clamp01((float)(now - note.Tick) / CastBook.NoteTicks);
            Vector2 at = HudPen.OnScreen(view, place, above + 0.9f + 1.4f * age);
            Color color = note.Kind == NoteKind.Blocked ? Look.Brass : note.Kind == NoteKind.Damage || note.Kind == NoteKind.Executed ? Color.white : Look.Parchment;
            // Beside each other, so a blocked hit and a status can both be read.
            float aside = note.Kind == NoteKind.Status ? 70 * scale : note.Kind == NoteKind.Shield ? -70 * scale : 0f;
            Pen.Write(new Rect(at.x - 150 * scale + aside, at.y - 15 * scale, 300 * scale, 30 * scale), note.Text, Look.Number, Palette.Faint(color, 1.4f - 1.4f * age));
        }

        private string Corrections(DuelSession session)
        {
            OwnHero own = session.Client.Own;
            if (own == null || !own.IsKnown) return null;
            if (own == correctedOwn && own.Corrections == correctedCount && own.Faults == correctedFaults) return corrections;
            (correctedOwn, correctedCount, correctedFaults) = (own, own.Corrections, own.Faults);
            return corrections = DuelText.Corrections(session);
        }
    }
}
