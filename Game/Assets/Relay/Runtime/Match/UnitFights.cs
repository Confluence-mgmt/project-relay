using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>The shot of a minion, a gate, a core or a camp, or the arrow of a hero. A picture only: whether it hits, the HP says.</summary>
    public readonly struct UnitShot
    {
        internal UnitShot(int ownerId, UnitKind kind, Team? team, int targetId, MapPoint place, MapPoint way, float metresPerTick, float metresLeft)
        {
            OwnerId = ownerId;
            Kind = kind;
            Team = team;
            TargetId = targetId;
            Place = place;
            Way = way;
            MetresPerTick = metresPerTick;
            MetresLeft = metresLeft;
        }

        public int OwnerId { get; }

        /// <summary>Of who shot it.</summary>
        public UnitKind Kind { get; }

        public Team? Team { get; }

        /// <summary><see cref="EntityIds.None"/> for one that flies straight on.</summary>
        public int TargetId { get; }

        public MapPoint Place { get; }

        /// <summary>Length 1.</summary>
        public MapPoint Way { get; }

        internal float MetresPerTick { get; }
        internal float MetresLeft { get; }
    }

    /// <summary>A unit that has just struck or shot.</summary>
    public readonly struct UnitBlow
    {
        internal UnitBlow(in UnitPose unit, int targetId)
        {
            Kind = unit.Kind;
            Place = unit.Position;
            TargetId = targetId;
        }

        public UnitKind Kind { get; }
        public MapPoint Place { get; }
        public int TargetId { get; }
    }

    /// <summary>
    /// What units do to others, for drawing only. The snapshots say who winds up for whom and on which tick that lands. On that tick a melee unit
    /// strikes and a ranged one shoots. The bolt of a camp is told by an event. Nothing in here is made anew on a frame.
    /// </summary>
    public sealed class UnitFights
    {
        // A shot that follows gives up after this way, so that none circles for ever around someone.
        private const float LongestFlightMetres = 30f;
        private const float BodyMetres = 0.5f;
        private const int SameTicks = 2;

        private struct Attack
        {
            public int UnitId, TargetId, LandTick;
            public bool IsOut, IsTold; // told by an event and not by a snapshot
            public UnitSnapshot? Aimed; // only for a bolt: who shot it, as he was when it left
        }

        private readonly List<Attack> attacks = new List<Attack>();
        private readonly List<UnitShot> shots = new List<UnitShot>();
        private readonly List<UnitBlow> blows = new List<UnitBlow>(64);
        private readonly Dictionary<int, double> lastBlow = new Dictionary<int, double>();
        private int seenTick = -1;
        private double last;

        public IReadOnlyList<UnitShot> Shots => shots;

        /// <summary>Who struck or shot in this very frame, to be heard.</summary>
        public IReadOnlyList<UnitBlow> Blows => blows;

        /// <summary>How long ago in ticks this unit struck or shot. Very long if it never did.</summary>
        public double SinceBlow(int id, double now) => lastBlow.TryGetValue(id, out double tick) ? now - tick : 1_000;

        /// <summary>Tell it every event once, in order. Only those of camps matter: they have no windup in the snapshots.</summary>
        public void Hear(CombatEventMessage e, SnapshotMessage newest)
        {
            if (e.Kind != SimEventKind.AttackStarted || !(newest?.Match?.Find(e.SourceId) is UnitSnapshot unit) || !(unit.Camp is CampKind kind)) return;
            if (e.TargetId == EntityIds.None) return; // a slam, which is in the snapshots
            int land = e.Tick + CampNumbers.Of(kind).TellTicks;
            if (IndexOf(unit.Id, land) >= 0) return;
            attacks.Add(new Attack { UnitId = unit.Id, TargetId = e.TargetId, LandTick = land, IsTold = true, Aimed = newest.Tick > land ? unit : (UnitSnapshot?)null });
        }

        /// <summary>The arrow of a hero, which has just left. It follows like that of a minion.</summary>
        public void Shoot(in ArrowShow arrow, IReadOnlyList<UnitPose> units, IReadOnlyList<HeroPose> heroes)
        {
            if (!Interpolation.TryFind(heroes, arrow.SourceId, out HeroPose hero) || !TryPlace(arrow.TargetId, units, heroes, out MapPoint target, out _)) return;
            shots.Add(new UnitShot(hero.EntityId, UnitKind.Hero, hero.Team, arrow.TargetId, hero.Position, (target - hero.Position).Normalized(), arrow.MetresPerTick, LongestFlightMetres));
        }

        /// <summary>Call it every frame, after the events.</summary>
        /// <param name="now">A <see cref="PictureClock"/> behind <see cref="ServerClock.Now"/>.</param>
        public void Update(SnapshotMessage newest, IReadOnlyList<UnitPose> units, IReadOnlyList<HeroPose> heroes, double now)
        {
            float passed = (float)Math.Max(0, now - last);
            last = now;
            blows.Clear();
            if (newest?.Match == null) return;
            if (newest.Tick != seenTick) Read(newest);
            seenTick = newest.Tick;

            for (int i = shots.Count - 1; i >= 0; i--)
                if (!TryFly(shots[i], passed, units, heroes, out UnitShot flown)) shots.RemoveAt(i);
                else shots[i] = flown;

            for (int i = 0; i < attacks.Count; i++)
            {
                Attack attack = attacks[i];
                if (attack.IsOut || now < attack.LandTick) continue;
                // The server aims on that very tick, so a bolt waits for the snapshot that knows of it. It has then flown for a moment already.
                if (attack.IsTold && attack.Aimed == null) continue;
                attack.IsOut = true;
                attacks[i] = attack;
                lastBlow[attack.UnitId] = attack.LandTick;
                if (DrawnUnits.TryFind(units, attack.UnitId, out UnitPose striker)) blows.Add(new UnitBlow(striker, attack.TargetId));
                if (TryRelease(attack, units, heroes, out UnitShot shot) && TryFly(shot, (float)(now - attack.LandTick), units, heroes, out shot)) shots.Add(shot);
            }
        }

        private void Read(SnapshotMessage newest)
        {
            for (int i = attacks.Count - 1; i >= 0; i--)
            {
                Attack attack = attacks[i];
                bool isPast = newest.Tick > attack.LandTick;
                UnitSnapshot? unit = newest.Match.Find(attack.UnitId);
                if (isPast && attack.IsTold && attack.Aimed == null)
                {
                    // The first one after the shot. Where the camp is drawn is some ticks older, and it turns with its target.
                    attack.Aimed = unit;
                    attacks[i] = attack;
                    if (unit != null) continue;
                }
                if (isPast ? attack.IsOut || attack.IsTold && attack.Aimed == null : !StillGoesOn(attack, unit)) attacks.RemoveAt(i);
            }
            var units = newest.Match.Units;
            for (int i = 0; i < units.Count; i++)
            {
                // A slam has no target. It is drawn from the snapshot alone, so that it goes away with the attack.
                if (!(units[i].Attack is UnitAttack started) || started.TargetId == EntityIds.None || IndexOf(units[i].Id, started.LandTick) >= 0) continue;
                attacks.Add(new Attack { UnitId = units[i].Id, TargetId = started.TargetId, LandTick = started.LandTick });
            }
        }

        // Its target may have died, or it has. An attack that is over before its tick lands on nobody.
        private static bool StillGoesOn(in Attack attack, UnitSnapshot? unit) =>
            unit is UnitSnapshot u && u.Hp > 0 && u.Mode != CampMode.Returning && (attack.IsTold || u.Attack?.LandTick == attack.LandTick);

        private int IndexOf(int unitId, int landTick)
        {
            for (int i = 0; i < attacks.Count; i++)
                if (attacks[i].UnitId == unitId && Math.Abs(attacks[i].LandTick - landTick) <= SameTicks) return i;
            return -1;
        }

        // Where the shot leaves. False for a blow.
        private static bool TryRelease(in Attack attack, IReadOnlyList<UnitPose> units, IReadOnlyList<HeroPose> heroes, out UnitShot shot)
        {
            shot = default;
            if (attack.Aimed is UnitSnapshot aimed)
            {
                CampNumbers camp = CampNumbers.Of(aimed.Camp.Value);
                // It flies where the camp looks and follows nobody.
                shot = new UnitShot(aimed.Id, aimed.Kind, null, EntityIds.None, MapPoint.From(aimed.Position), new MapPoint(aimed.Facing.X, aimed.Facing.Y).Normalized(),
                    PerTick(camp.BoltMmPerSec), camp.ReachMm / 1000f);
                return camp.BoltMmPerSec > 0;
            }
            if (!DrawnUnits.TryFind(units, attack.UnitId, out UnitPose unit) || unit.Camp.HasValue) return false;
            int speed = LaneNumbers.Of(unit.Kind).ShotMmPerSec;
            if (speed == 0 || !TryPlace(attack.TargetId, units, heroes, out MapPoint target, out _)) return false;
            shot = new UnitShot(unit.Id, unit.Kind, unit.Team, attack.TargetId, unit.Position, (target - unit.Position).Normalized(), PerTick(speed), LongestFlightMetres);
            return true;
        }

        private static float PerTick(int mmPerSec) => mmPerSec / 1000f / Simulation.TicksPerSecond;

        private static bool TryFly(in UnitShot shot, float ticks, IReadOnlyList<UnitPose> units, IReadOnlyList<HeroPose> heroes, out UnitShot flown)
        {
            float step = Math.Min(shot.MetresPerTick * ticks, shot.MetresLeft);
            MapPoint way = shot.Way;
            flown = shot;
            if (shot.TargetId != EntityIds.None)
            {
                if (!TryPlace(shot.TargetId, units, heroes, out MapPoint target, out float radius)) return false;
                MapPoint left = target - shot.Place;
                if (left.Length <= radius + step) return false;
                way = left.Normalized();
            }
            else if (IsTouching(shot.Place, heroes)) return false;
            flown = new UnitShot(shot.OwnerId, shot.Kind, shot.Team, shot.TargetId, shot.Place + way * step, way, shot.MetresPerTick, shot.MetresLeft - step);
            return flown.MetresLeft > 0f;
        }

        private static bool IsTouching(MapPoint place, IReadOnlyList<HeroPose> heroes)
        {
            for (int i = 0; i < heroes.Count; i++)
                if (heroes[i].IsAlive && (heroes[i].Position - place).Length <= BodyMetres + CampNumbers.BoltWidthMm / 2000f) return true;
            return false;
        }

        private static bool TryPlace(int id, IReadOnlyList<UnitPose> units, IReadOnlyList<HeroPose> heroes, out MapPoint place, out float radius)
        {
            place = default;
            radius = BodyMetres;
            if (EntityIds.IsHero(id))
            {
                if (!Interpolation.TryFind(heroes, id, out HeroPose hero) || !hero.IsAlive) return false;
                place = hero.Position;
                return true;
            }
            if (!DrawnUnits.TryFind(units, id, out UnitPose unit) || !unit.IsAlive) return false;
            place = unit.Position;
            radius = unit.Radius;
            return true;
        }
    }
}
