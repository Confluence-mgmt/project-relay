using System.Collections.Generic;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Everything on the screen that a duel does not have: units, what they do, the small map and the numbers of the match. In a duel the snapshots have
    /// no units, and then all of this stays empty.
    /// </summary>
    public sealed class MatchView
    {
        private readonly List<UnitPose> units = new List<UnitPose>();
        private readonly UnitPainter painter;
        private readonly SmithPainter smithPainter;
        private readonly RampartPainter ramparts;
        private readonly MatchHud hud = new MatchHud();
        private readonly SmithBar smithBar = new SmithBar();
        private readonly ClaimKey claimKey = new ClaimKey();
        private readonly Minimap minimap;
        private readonly MapShapes shapes;
        private readonly GameObject[] towers; // by structure, as the ids go
        private int gone; // how many structures are taken off the map

        /// <param name="map">The object that <see cref="MapView"/> built the map under.</param>
        public MatchView(Transform map, MapShapes shapes, Palette palette)
        {
            this.shapes = shapes;
            painter = new UnitPainter(palette);
            smithPainter = new SmithPainter(palette);
            ramparts = new RampartPainter(palette);
            freeWay = FreeWay;
            minimap = new Minimap(shapes);
            towers = MapView.Structures(map, shapes);
        }

        public UnitFights Fights { get; private set; } = new UnitFights();
        public MatchPanel Panel { get; } = new MatchPanel();

        /// <summary>The units drawn in the last frame.</summary>
        public IReadOnlyList<UnitPose> Units => units;

        public RecallShow Recall { get; } = new RecallShow();
        public SmithShow Smith { get; } = new SmithShow();

        /// <summary>Whether F is down for the Smith.</summary>
        public bool HoldsClaim => claimKey.IsHeld;

        /// <summary>Why the own claim is over, once.</summary>
        public bool TryTakeClaimEnd(out string why)
        {
            (why, claimEnd) = (claimEnd, null);
            return why != null;
        }

        private string claimEnd;
        private CastBook casts;
        private readonly System.Func<MapPoint, MapPoint, int, float> freeWay; // kept, or every frame would make a new one

        private float FreeWay(MapPoint from, MapPoint way, int rangeMm) => casts.FreeWay(from, way, rangeMm);

        /// <summary>What was announced since the last frame, to be heard.</summary>
        public List<AnnouncementMessage> Told { get; } = new List<AnnouncementMessage>();

        /// <summary>The same of the Smith.</summary>
        public List<SmithEventMessage> SmithSaid { get; } = new List<SmithEventMessage>();

        /// <summary>Another match. All gates stand again.</summary>
        public void Forget()
        {
            units.Clear();
            Fights = new UnitFights();
            Panel.Forget();
            Recall.Forget();
            Told.Clear();
            SmithSaid.Clear();
            Smith.Forget();
            claimKey.Forget();
            claimEnd = null;
            PointedAt = EntityIds.None;
            gone = 0;
            shapes.StandAll();
            foreach (GameObject tower in towers) tower.SetActive(true);
        }

        public void Hear(CombatEventMessage happened, SnapshotMessage newest, int ownHeroId)
        {
            Fights.Hear(happened, newest);
            Recall.Hear(happened, ownHeroId);
            Smith.Hear(happened);
        }

        /// <summary>Call it every frame, after the events and when the heroes have their places.</summary>
        public void Follow(DuelSession session, IReadOnlyList<HeroPose> heroes)
        {
            MatchClient client = session.Client;
            SnapshotMessage newest = client.State.Newest;
            Told.Clear();
            SmithSaid.Clear();
            while (client.State.TryTakeAnnouncement(out var told))
            {
                Told.Add(told);
                Panel.Hear(told, client.HeroId, Time.realtimeSinceStartupAsDouble, session.Who);
                Recall.Hear(told, client.HeroId, session.Who);
            }
            casts = session.Casts;
            while (client.State.TryTakeSmithEvent(out var said))
            {
                SmithSaid.Add(said);
                Smith.Hear(said, freeWay, said.HeroId == EntityIds.None ? (Team?)null : LineUp.TeamOf(said.HeroId - EntityIds.FirstHero));
                if (MatchText.Of(said, client.HeroId, session.Who) is string line) Panel.Tell(line, Time.realtimeSinceStartupAsDouble);
                if (said.Kind == SmithEventKind.ClaimBroken && said.HeroId == client.HeroId) claimEnd = MatchText.ClaimStopped(said.ClaimBreak);
            }
            Smith.Read(newest, session.Picture.Now);
            while (session.Who.TryTakeNews(out string change)) Panel.Tell(change, Time.realtimeSinceStartupAsDouble);
            Recall.Read(client.Status == ClientStatus.Playing ? newest : null, client.HeroId, session.Clock.Now);
            Panel.Read(newest, client.HeroId, session.Clock.Now, Time.realtimeSinceStartupAsDouble);
            if (Panel.IsMatch) Panel.Scores.Read(newest, client.State.Scores);
            DrawnUnits.At(client.State.Recent, session.Clock.Shown, units);
            Fights.Update(newest, units, heroes, session.Picture.Now);
            while (session.Casts.TryTakeArrow(out ArrowShow arrow)) Fights.Shoot(arrow, units, heroes);
            for (; gone < Panel.Fallen.Count; gone++)
            {
                int structure = Panel.Fallen[gone] - EntityIds.FirstStructure;
                if (structure >= towers.Length) continue;
                towers[structure].SetActive(false);
                shapes.Fall(structure);
            }
        }

        /// <summary>Whom a right click would attack now, by the very rule of the click. <see cref="EntityIds.None"/> for nobody.</summary>
        public int PointedAt { get; private set; }

        /// <summary>Call it when the camera and everybody have their places. Also in a duel.</summary>
        /// <param name="isFree">False while a window has the mouse: then a click would attack nobody.</param>
        public void Point(DuelSession session, Camera view, IReadOnlyList<HeroPose> heroes, bool isFree)
        {
            PointedAt = EntityIds.None;
            if (!isFree) return;
            DuelButtons mouse = DuelControls.Read(view);
            if (!mouse.HasCursor || session.Client.Status != ClientStatus.Playing || Panel.IsMatch && Minimap.TryRead(view, mouse.Mouse, out _)) return;
            PointedAt = DuelInput.EnemyAt(heroes, DuelInput.TeamOf(session.Client), mouse.Cursor, units);
            if (Interpolation.TryFind(heroes, PointedAt, out HeroPose hero)) painter.DrawTarget(hero.Position, DuelInput.BodyRadius);
            else if (DrawnUnits.TryFind(units, PointedAt, out UnitPose unit)) painter.DrawTarget(unit.Position, unit.Radius);
        }

        /// <summary>Whether this order is on a core that nothing hurts yet.</summary>
        public bool IsOnClosedCore(in OrderMark mark, SnapshotMessage newest) =>
            newest?.Match != null && DrawnUnits.TryFind(units, mark.TargetId, out UnitPose unit) && MatchPanel.IsClosed(newest.Match, unit);

        public void Draw(DuelSession session, IReadOnlyList<HeroPose> heroes)
        {
            SnapshotMessage newest = session.Client.State.Newest;
            Team mine = DuelInput.TeamOf(session.Client);
            // A duel can have walls too.
            if (newest != null) ramparts.Draw(newest.Ramparts, session.Picture.Now, mine);
            if (!Panel.IsMatch) return;
            smithPainter.Draw(Smith, heroes, session.Picture.Now, mine, freeWay);
            painter.Draw(newest, units, heroes, Fights, session.Picture.Now, session.Client.HeroId, PointedAt);
            for (int i = 0; i < heroes.Count; i++)
                if (heroes[i].IsAlive && Interpolation.TryFind(newest, heroes[i].EntityId, out var hero) && hero.IsImmune) painter.DrawSafe(heroes[i]);
        }

        /// <param name="hasTable">The table of all six lies on top. The news would come out from under it.</param>
        public void DrawHud(HudPen pen, Camera view, DuelSession session, IReadOnlyList<HeroPose> heroes, bool hasTable)
        {
            if (!Panel.IsMatch || !pen.PrepareFight(view)) return;
            hud.Draw(pen, view, Panel, session.Client.HeroId, Recall.Channel, !hasTable);
            minimap.Draw(pen, view, units, heroes, session.Client.HeroId, Smith);
            Rect area = HudPen.Area(view);
            bool isOvertime = Panel.Phase.Status == MatchStatus.Overtime;
            smithBar.Draw(pen, area, area.y + ((isOvertime ? ScoreBar.OvertimeHeight : ScoreBar.Height) + 4f) * pen.Scale, Smith, session.Clock.Now, session.Who, session.Client.HeroId);
            smithBar.DrawKey(pen, view, Smith, heroes, session.Client.HeroId, claimKey);
        }

        /// <summary>F, and where the rams go.</summary>
        public void Claim(DuelSession session, in DuelButtons pressed) => claimKey.Follow(session.Client, pressed, Smith);

        /// <summary>A right click on the small map is an order to walk there. A left one says which road the rams of a claim take.</summary>
        public void ReadMinimap(Camera view, ref DuelButtons pressed)
        {
            if (Panel.IsMatch && pressed.LeftClick && Minimap.TryRead(view, pressed.Mouse, out MapPoint road)) pressed.Lane = road.Y >= 0f ? SmithLane.Upper : SmithLane.Lower;
            if (!Panel.IsMatch || !pressed.RightClick || !Minimap.TryRead(view, pressed.Mouse, out MapPoint place)) return;
            pressed.RightClick = false;
            pressed.WalkTo = place;
        }

        /// <summary>The mark of an order on a unit goes where the unit is now.</summary>
        public OrderMark Follow(in OrderMark mark) => mark.TargetId != EntityIds.None && DrawnUnits.TryFind(units, mark.TargetId, out UnitPose unit)
            ? new OrderMark(mark.Verb, unit.Position, mark.TargetId, mark.IsTaken) : mark;

        public void Destroy() => minimap.Destroy();
    }
}
