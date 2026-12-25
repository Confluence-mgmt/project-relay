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
    /// What only a whole match has, around the picture: the <see cref="ScoreBar"/> above, the news on the left, and the camps beside the small map, where
    /// one looks for what to do next. Everything comes from <see cref="MatchPanel"/>. A line is only written anew when its number changes.
    /// </summary>
    public sealed class MatchHud
    {
        private const int Camps = 6;
        private const float Row = 19f, Wide = 220f, Column = 68f;
        private const float NewsWidth = 590f, NewsFrom = 16f;
        private static readonly string[] CampNames = { "Fang", "Shell", "Ember" };

        private readonly KeptText own = new KeptText();
        private readonly KeptText[] timers = KeptText.Many(Camps);
        private readonly ShortText[] news = ShortText.Many(MatchPanel.MostNews);

        public void Draw(HudPen pen, Camera view, MatchPanel panel, int ownHeroId, ChannelShow? channel, bool hasNews)
        {
            Rect area = HudPen.Area(view);
            DrawTimers(pen, panel, Minimap.Place(view), ownHeroId <= WorldState.SeatCount / 2 ? Team.Blue : Team.Red);
            // The score bar begins there.
            float wide = Mathf.Min(NewsWidth, area.width / pen.Scale / 2f - ScoreBar.Half - NewsFrom - Look.Gap);
            for (int i = 0; hasNews && i < panel.News.Count; i++)
                pen.Write(pen.Place(area, NewsFrom, 14f + 27f * i, wide, 25f), news[i].Of(pen, panel.News[i].Text, Look.Body, wide), Look.Body, Look.Parchment, TextAnchor.MiddleLeft);
            if (panel.OwnReturn is int seconds)
            {
                Rect box = pen.Place(area, area.width / pen.Scale / 2f - 190f, 116f, 380f, 64f);
                pen.DrawPlate(box, Look.Ink);
                pen.Put(box, own.Of(seconds, s => $"You are back in {s}"), Look.Heading, Look.Parchment);
            }
            if (channel is ChannelShow running) DrawChannel(pen, area, running);
        }

        private void DrawTimers(HudPen pen, MatchPanel panel, Rect map, Team mine)
        {
            float unit = pen.Scale, tall = 4f * Row + Look.Gap;
            var box = new Rect(map.xMax - Wide * unit, map.y - (tall + Look.Gap) * unit, Wide * unit, tall * unit);
            pen.DrawPlate(box, Look.Ink);
            pen.Put(pen.Place(box, Wide - 2f * Column - 4f, 4f, Column, Row), "ours", Look.Small, Look.Of(mine));
            pen.Put(pen.Place(box, Wide - Column - 4f, 4f, Column, Row), "theirs", Look.Small, Look.Of(mine == Team.Blue ? Team.Red : Team.Blue));
            for (int kind = 0; kind < CampNames.Length; kind++)
                pen.Put(pen.Place(box, 12f, 4f + (kind + 1) * Row, 60f, Row), CampNames[kind], Look.Small, Look.Parchment, TextAnchor.MiddleLeft);
            for (int i = 0; i < panel.Timers.Count; i++)
            {
                CampTimerSnapshot timer = panel.Timers[i];
                int camp = timer.CampId - EntityIds.FirstCamp;
                if (camp < 0 || camp >= Camps) continue;
                bool isOurs = camp < Camps / 2 == (mine == Team.Blue);
                string text = timers[camp].Of((int)timer.Kind * 100_000L + (timer.Kind == CampTimerKind.Returns ? panel.SecondsUntil(timer.ReturnTick) : 0), n => TimerLine(n));
                Color color = timer.Kind == CampTimerKind.Standing ? Look.Brass : timer.Kind == CampTimerKind.Returns ? Look.Parchment : Look.Quiet;
                pen.Put(pen.Place(box, Wide - (isOurs ? 2f : 1f) * Column - 4f, 4f + (camp % 3 + 1) * Row, Column, Row), text, Look.Small, color);
            }
        }

        // Above the lines over the console, and below what has to stay free around him.
        private static void DrawChannel(HudPen pen, Rect area, ChannelShow channel)
        {
            float unit = pen.Scale;
            var box = new Rect(area.center.x - 160f * unit, area.yMax - (FightConsole.Height + 64f) * unit, 320f * unit, 24f * unit);
            pen.Fill(new Rect(box.x - 2f, box.y - 2f, box.width + 4f, box.height + 4f), Look.Hollow);
            pen.Fill(new Rect(box.x, box.y, box.width * Mathf.Clamp01(channel.Done), box.height), Palette.Recall);
            pen.Write(box, channel.Name, Look.Body, Look.Parchment);
        }

        private static string TimerLine(long both) => MatchText.Timer((CampTimerKind)(both / 100_000), (int)(both % 100_000));
    }
}
