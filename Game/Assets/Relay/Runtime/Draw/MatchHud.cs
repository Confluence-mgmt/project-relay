using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Something the own hero does for a while and that a blow can stop. A recall, see <see cref="RecallShow"/>.</summary>
    public readonly struct ChannelShow
    {
        public ChannelShow(string name, float done)
        {
            Name = name;
            Done = done;
        }

        public string Name { get; }

        /// <summary>From 0 to 1.</summary>
        public float Done { get; }
    }

    /// <summary>
    /// The writing that only a whole match has: clock, gates, own gold and rank, camp timers, who is back when, and the news. Everything comes from
    /// <see cref="MatchPanel"/>. A line is only written anew when its number changes.
    /// </summary>
    public sealed class MatchHud
    {
        private const int Camps = 6;
        private static readonly string[] CampNames = { "Fang", "Shell", "Ember" };

        private readonly KeptText clock = new KeptText(), blueGates = new KeptText(), redGates = new KeptText(), gold = new KeptText(), rank = new KeptText(), gain = new KeptText(), own = new KeptText(), ring = new KeptText();
        private readonly KeptText[] timers = KeptText.Many(Camps), returns = KeptText.Many(WorldState.SeatCount);

        public void Draw(HudPen pen, Camera view, MatchPanel panel, int ownHeroId, ChannelShow? channel, WhoIsWho who)
        {
            Rect area = HudPen.Area(view);
            float scale = pen.Scale;
            Team mine = ownHeroId <= WorldState.SeatCount / 2 ? Team.Blue : Team.Red;

            // Under the line about the connection: the gates of both sides, and the clock between them.
            var middle = new Rect(area.center.x - 70f * scale, area.y + 68f * scale, 140f * scale, 40f * scale);
            pen.Fill(new Rect(middle.x - 130f * scale, middle.y, middle.width + 260f * scale, middle.height), new Color(0f, 0f, 0f, 0.55f));
            pen.Write(middle, clock.Of(panel.Tick / Simulation.TicksPerSecond, s => MatchText.Clock(s * Simulation.TicksPerSecond)), 30, Color.white);
            pen.Write(new Rect(middle.x - 130f * scale, middle.y, 130f * scale, middle.height), blueGates.Of(panel.GatesOf(Team.Blue), n => Gates(n)), 18, Light(Team.Blue));
            pen.Write(new Rect(middle.xMax, middle.y, 130f * scale, middle.height), redGates.Of(panel.GatesOf(Team.Red), n => Gates(n)), 18, Light(Team.Red));
            DrawOvertime(pen, panel, new Rect(middle.x - 130f * scale, middle.yMax + 4f * scale, middle.width + 260f * scale, 30f * scale));

            DrawOwn(pen, panel, area);
            DrawTimers(pen, panel, area, mine);
            DrawReturns(pen, panel, area, ownHeroId, who);
            for (int i = 0; i < panel.News.Count; i++)
                pen.Write(new Rect(area.x + 16f * scale, area.y + (190f + 27f * i) * scale, 460f * scale, 25f * scale), panel.News[i].Text, 18, Palette.Pale, TextAnchor.MiddleLeft);
            if (channel is ChannelShow running) DrawChannel(pen, area, running);
        }

        /// <summary>Blue on the left and red on the right, by lane: above, jungle, below. A bot is called one.</summary>
        public void DrawLineUp(HudPen pen, Camera view, WhoIsWho who)
        {
            Rect area = HudPen.Area(view);
            float scale = pen.Scale;
            int each = WorldState.SeatCount / 2;
            var box = new Rect(area.center.x - 330f * scale, area.y + 150f * scale, 660f * scale, (each * 34f + 20f) * scale);
            pen.Fill(box, new Color(0f, 0f, 0f, 0.8f));
            for (int seat = 0; seat < who.Lines.Count; seat++)
            {
                Team team = LineUp.TeamOf(seat);
                var line = new Rect(box.x + ((team == Team.Blue ? 14f : 344f) * scale), box.y + (10f + 34f * (seat % each)) * scale, 306f * scale, 34f * scale);
                pen.Write(line, who.Lines[seat], 20, Light(team), TextAnchor.MiddleLeft);
            }
        }

        private void DrawOwn(HudPen pen, MatchPanel panel, Rect area)
        {
            float scale = pen.Scale;
            var box = new Rect(area.x + 12f * scale, area.y + 8f * scale, 250f * scale, 66f * scale);
            pen.Fill(box, new Color(0f, 0f, 0f, 0.55f));
            pen.Write(new Rect(box.x + 10f * scale, box.y + 2f * scale, 150f * scale, 32f * scale), gold.Of(panel.Gold, g => $"{g} gold"), 24, Palette.Gold, TextAnchor.MiddleLeft);
            // Both numbers in one, because the line depends on both.
            pen.Write(new Rect(box.x + 10f * scale, box.y + 34f * scale, 230f * scale, 26f * scale), rank.Of(panel.Rank * 1_000_000L + panel.NextRankGold, n => RankLine(n)), 18, Color.white, TextAnchor.MiddleLeft);
            if (panel.Gain > 0) pen.Write(new Rect(box.xMax - 90f * scale, box.y + 2f * scale, 80f * scale, 32f * scale), gain.Of(panel.Gain, g => $"+{g}"), 24, Color.white, TextAnchor.MiddleRight);
        }

        private void DrawTimers(HudPen pen, MatchPanel panel, Rect area, Team mine)
        {
            float scale = pen.Scale, row = 25f * scale;
            var box = new Rect(area.xMax - 252f * scale, area.y + 8f * scale, 240f * scale, 4f * row + 6f * scale);
            pen.Fill(box, new Color(0f, 0f, 0f, 0.55f));
            pen.Write(new Rect(box.x + 80f * scale, box.y + 2f * scale, 80f * scale, row), "ours", 16, Light(mine));
            pen.Write(new Rect(box.x + 160f * scale, box.y + 2f * scale, 80f * scale, row), "theirs", 16, Light(mine == Team.Blue ? Team.Red : Team.Blue));
            for (int kind = 0; kind < CampNames.Length; kind++)
                pen.Write(new Rect(box.x + 10f * scale, box.y + (kind + 1) * row, 70f * scale, row), CampNames[kind], 18, Color.white, TextAnchor.MiddleLeft);
            for (int i = 0; i < panel.Timers.Count; i++)
            {
                CampTimerSnapshot timer = panel.Timers[i];
                int camp = timer.CampId - EntityIds.FirstCamp;
                if (camp < 0 || camp >= Camps) continue;
                bool isOurs = camp < Camps / 2 == (mine == Team.Blue);
                string text = timers[camp].Of((int)timer.Kind * 100_000L + (timer.Kind == CampTimerKind.Returns ? panel.SecondsUntil(timer.ReturnTick) : 0), n => TimerLine(n));
                Color color = timer.Kind == CampTimerKind.Standing ? Palette.Gold : timer.Kind == CampTimerKind.Returns ? Color.white : Palette.Pale;
                pen.Write(new Rect(box.x + (isOurs ? 80f : 160f) * scale, box.y + (camp % 3 + 1) * row, 80f * scale, row), text, 18, color);
            }
        }

        private void DrawReturns(HudPen pen, MatchPanel panel, Rect area, int ownHeroId, WhoIsWho who)
        {
            float scale = pen.Scale;
            int line = 0;
            for (int i = 0; i < panel.Returns.Count; i++)
            {
                int id = panel.Returns[i].HeroId;
                if (id == ownHeroId) continue;
                string text = returns[id - EntityIds.FirstHero].Of(panel.SecondsUntil(panel.Returns[i].Tick), who.NameOf(id), (n, name) => $"{name} back in {n}");
                pen.Write(new Rect(area.x + 16f * scale, area.y + (82f + 25f * line++) * scale, 240f * scale, 24f * scale), text, 17, Light(id <= WorldState.SeatCount / 2 ? Team.Blue : Team.Red), TextAnchor.MiddleLeft);
            }
            if (!(panel.OwnReturn is int seconds)) return;
            var box = new Rect(area.center.x - 220f * scale, area.center.y - 190f * scale, 440f * scale, 64f * scale);
            pen.Fill(box, new Color(0f, 0f, 0f, 0.7f));
            pen.Write(box, own.Of(seconds, s => $"You are back in {s}"), 36, Color.white);
        }

        private void DrawOvertime(HudPen pen, MatchPanel panel, Rect line)
        {
            if (panel.Phase.Status != MatchStatus.Overtime) return;
            int held = panel.Phase.RingHolder.HasValue ? 100 * panel.Phase.RingTicks / RingProgress.CaptureTicks : 0;
            pen.Write(line, ring.Of(((int?)panel.Phase.RingHolder ?? 2) * 1_000L + held, n => RingLine(n)), 22, panel.Phase.RingHolder is Team holder ? Light(holder) : Palette.Gold);
        }

        private static void DrawChannel(HudPen pen, Rect area, ChannelShow channel)
        {
            float scale = pen.Scale;
            var box = new Rect(area.center.x - 160f * scale, area.yMax - 270f * scale, 320f * scale, 26f * scale);
            pen.Fill(new Rect(box.x - 2f, box.y - 2f, box.width + 4f, box.height + 4f), Color.black);
            pen.Fill(new Rect(box.x, box.y, box.width * Mathf.Clamp01(channel.Done), box.height), Palette.Recall);
            pen.Write(box, channel.Name, 18, Color.white);
        }

        private static string Gates(long standing) => standing == 1 ? "1 gate" : $"{standing} gates";

        private static string RankLine(long both) => both % 1_000_000 == 0 ? $"Rank {both / 1_000_000}, the highest" : $"Rank {both / 1_000_000}, next at {both % 1_000_000}";

        private static string TimerLine(long both) => MatchText.Timer((CampTimerKind)(both / 100_000), (int)(both % 100_000));

        private static string RingLine(long both) => both / 1_000 == 2 ? "OVERTIME: nobody holds the ring" : $"OVERTIME: {DuelText.NameOf((Team)(both / 1_000))} holds the ring {both % 1_000}%";

        private static Color Light(Team team) => Color.Lerp(Palette.Of(team), Color.white, 0.4f);
    }
}
