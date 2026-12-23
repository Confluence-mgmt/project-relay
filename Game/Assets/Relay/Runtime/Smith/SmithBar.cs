using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// What is written about the Smith: one line under the clock, from his warning until his rams have come, and the key in front of him for whoever can
    /// claim him now.
    /// </summary>
    public sealed class SmithBar
    {
        private readonly KeptText upper = new KeptText(), lower = new KeptText();
        private const float Tall = 34f, Wide = 480f, Near = 6f, Below = 4.5f;

        private readonly KeptText line = new KeptText(), claimer = new KeptText();
        private readonly KeptText[] rams = KeptText.Many(2);
        private readonly ShortText[] names = ShortText.Many(WorldState.SeatCount);

        /// <param name="top">Where the score bar ends.</param>
        /// <param name="tick">The server's by now.</param>
        public void Draw(HudPen pen, Rect area, float top, SmithShow smith, double tick, WhoIsWho who, int ownHeroId)
        {
            float unit = pen.Scale;
            var box = new Rect(area.center.x - Wide * unit / 2f, top, Wide * unit, Tall * unit);
            if (smith.IsHere && smith.Now.Claims.Count > 0) DrawClaim(pen, box, smith, tick, who, ownHeroId);
            else if (smith.IsHere) DrawHere(pen, box, smith, tick);
            else if (smith.ComesOn is int comes)
            {
                pen.DrawPlate(box, Look.Ink);
                pen.Put(box, line.Of(MatchText.SecondsUntil(comes, tick), s => $"The Smith comes in {s}"), Look.Body, Look.Brass);
            }
            else if (smith.Now != null) DrawRams(pen, box, smith.Now, tick);
        }

        private void DrawHere(HudPen pen, Rect box, SmithShow smith, double tick)
        {
            pen.DrawPlate(box, Look.Ink);
            if (smith.IsKneeling) pen.Round(box, Look.Brass, Look.Corner, Look.Line);
            int left = smith.GoesOn is int goes ? MatchText.SecondsUntil(goes, tick) : 0;
            string what = line.Of(left + (smith.IsKneeling ? 1_000 : 2_000 + 1_000 * smith.Now.BrokenSeals), n => n < 2_000 ? $"The Smith kneels   {n % 1_000} s" : $"The Smith   {4 - n / 1_000} of 2 seals   {n % 1_000} s");
            pen.Put(box, what, Look.Body, smith.IsKneeling ? Look.Brass : Look.Parchment);
        }

        // Who, how far, and where the rams will go. The part that is done has a bright end, so it is seen without its colour too.
        private void DrawClaim(HudPen pen, Rect box, SmithShow smith, double tick, WhoIsWho who, int ownHeroId)
        {
            SmithClaimSnapshot first = smith.Now.Claims[0];
            Team team = LineUp.TeamOf(first.HeroId - EntityIds.FirstHero);
            float done = SmithShow.Done(first, tick), unit = pen.Scale;
            pen.DrawPlate(box, Look.Ink);
            pen.Fill(new Rect(box.x, box.y, box.width * done, box.height), Palette.Faint(Look.Of(team), 0.45f));
            pen.Fill(new Rect(box.x + box.width * done - 2f * unit, box.y, 3f * unit, box.height), Look.Parchment);
            string name = names[first.HeroId - EntityIds.FirstHero].Of(pen, who.NameOf(first.HeroId), Look.Body, 200f);
            // The name of a bot says his side already, that of a person does not.
            int whose = first.HeroId == ownHeroId ? 1_000 : name.StartsWith(DuelText.NameOf(team), System.StringComparison.Ordinal) ? 0 : team == Team.Red ? 3_000 : 2_000;
            string text = claimer.Of(whose + (first.Ping is SmithLane lane ? (int)lane : 0) * 100 + smith.Now.Claims.Count, name, (n, whom) => $"{(n >= 2_000 ? $"{whom} claims for {(n >= 3_000 ? "red" : "blue")}" : n >= 1_000 ? "You claim" : whom + " claims")}{(n % 1_000 >= 200 ? ", lower road" : n % 1_000 >= 100 ? ", upper road" : "")}{(n % 100 > 1 ? $"   +{n % 100 - 1} more" : "")}");
            pen.Put(box, text, Look.Body, Look.Parchment);
        }

        private void DrawRams(HudPen pen, Rect box, SmithSnapshot smith, double tick)
        {
            float half = (box.width - Look.Gap * pen.Scale) / 2f;
            bool isBoth = smith.BlueRams.HasValue && smith.RedRams.HasValue;
            if (smith.BlueRams is SmithRamsSnapshot blue) Rams(pen, isBoth ? new Rect(box.x, box.y, half, box.height) : box, blue, Team.Blue, tick);
            if (smith.RedRams is SmithRamsSnapshot red) Rams(pen, isBoth ? new Rect(box.xMax - half, box.y, half, box.height) : box, red, Team.Red, tick);
        }

        private void Rams(HudPen pen, Rect box, in SmithRamsSnapshot coming, Team team, double tick)
        {
            pen.DrawPlate(box, Look.Ink);
            pen.Fill(new Rect(box.x, box.y, 4f * pen.Scale, box.height), Look.Of(team));
            string text = rams[(int)team].Of((((long)team * 10 + (int)coming.Lane) * 100 + coming.Count) * 1_000 + MatchText.SecondsUntil(coming.WaveTick, tick),
                n => $"{(n / 1_000_000 == 0 ? "Blue" : "Red")}: {n / 1_000 % 100} {(n / 1_000 % 100 == 1 ? "ram" : "rams")} {(n / 100_000 % 10 == 1 ? "upper" : "lower")} in {n % 1_000} s");
            pen.Put(box, text, Look.Body, Look.Of(team));
        }

        /// <summary>The key, only for whoever could use it: he kneels, and the own hero lives and is near. While he claims, the two roads.</summary>
        public void DrawKey(HudPen pen, Camera view, SmithShow smith, IReadOnlyList<HeroPose> heroes, int ownHeroId, ClaimKey held)
        {
            if (!smith.IsKneeling || !Interpolation.TryFind(heroes, ownHeroId, out HeroPose own) || !own.IsAlive || own.Position.Length > Near) return;
            float unit = pen.Scale;
            // South of the ring and its arcs: the names of all who stand around him are higher. Never over the console.
            Vector2 at = HudPen.OnScreen(view, new MapPoint(0f, -Below), 0f);
            at.y = Mathf.Min(at.y, HudPen.Area(view).yMax - (FightConsole.Height + 60f) * unit);
            if (smith.ClaimOf(ownHeroId) is SmithClaimSnapshot claim)
            {
                Road(pen, new Rect(at.x - 128f * unit, at.y, 124f * unit, 36f * unit), upper.Of(KeyCaps.Round, _ => $"{KeyCaps.ShortOf(GameAction.ChooseLeft)}  upper"), claim.Ping == SmithLane.Upper);
                Road(pen, new Rect(at.x + 4f * unit, at.y, 124f * unit, 36f * unit), lower.Of(KeyCaps.Round, _ => $"{KeyCaps.ShortOf(GameAction.ChooseRight)}  lower"), claim.Ping == SmithLane.Lower);
                return;
            }
            bool isInReach = SmithShow.IsInReach(own.Position);
            var key = new Rect(at.x - 24f * unit, at.y, 48f * unit, 48f * unit);
            pen.DrawPlate(key, isInReach ? held.IsHeld && !held.IsTooOld ? Look.Parchment : Look.Brass : Look.Plate);
            pen.Put(key, KeyCaps.ShortOf(GameAction.Interact), KeyCaps.ShortOf(GameAction.Interact).Length > 1 ? Look.Small : Look.Key, isInReach ? Look.Hollow : Look.Quiet);
            pen.Write(new Rect(key.x - 78f * unit, key.y + 12f * unit, 74f * unit, 24f * unit), !isInReach ? "Closer" : held.IsTooOld ? "Again" : "Hold", Look.Body, isInReach ? Look.Parchment : Look.Quiet);
        }

        private static void Road(HudPen pen, Rect where, string name, bool isChosen)
        {
            pen.DrawPlate(where, isChosen ? Look.Brass : Look.Ink);
            pen.Put(where, name, Look.Body, isChosen ? Look.Hollow : Look.Parchment);
        }
    }
}
