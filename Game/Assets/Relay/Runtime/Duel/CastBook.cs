using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>A cast that is to be drawn.</summary>
    public sealed class CastShow
    {
        internal CastShow(int castId, int sourceId, AbilitySlot slot, int startTick, int endTick)
        {
            CastId = castId;
            SourceId = sourceId;
            Slot = slot;
            StartTick = startTick;
            EndTick = endTick;
        }

        public int CastId { get; }
        public int SourceId { get; }
        public AbilitySlot Slot { get; }
        public int StartTick { get; }

        /// <summary>The first tick on which nothing of it is drawn any more.</summary>
        public int EndTick { get; }

        /// <summary>Where the hero faced when it cast. It does not turn with the hero.</summary>
        public MapPoint Facing { get; internal set; }

        /// <summary>False as long as no snapshot from after the start was there. Until then the facing may still change.</summary>
        internal bool IsFacingFinal { get; set; }

        /// <summary>How many blows or shots the server said are out.</summary>
        public int Releases { get; internal set; }

        /// <summary>The tick of the last of them.</summary>
        public int LastReleaseTick { get; internal set; }
    }

    /// <summary>A Dragon Kick in the air.</summary>
    public sealed class ShotShow
    {
        internal ShotShow(int castId, int sourceId, MapPoint origin, MapPoint facing, int startTick, double endTick)
        {
            CastId = castId;
            SourceId = sourceId;
            Origin = origin;
            Facing = facing;
            StartTick = startTick;
            EndTick = endTick;
        }

        public int CastId { get; }
        public int SourceId { get; }
        public MapPoint Origin { get; }
        public MapPoint Facing { get; }
        public int StartTick { get; }
        public double EndTick { get; internal set; }

        /// <summary>Its middle. The way it flies is fixed, see <see cref="Projectile.PositionAt"/>.</summary>
        public MapPoint PositionAt(double tick) =>
            Origin + Facing * (float)(Math.Max(0, tick - StartTick) * CastBook.DragonMetresPerTick);
    }

    /// <summary>A basic attack that is winding up.</summary>
    public readonly struct WindupShow
    {
        internal WindupShow(int castId, int sourceId, int targetId, int startTick, int releaseTick)
        {
            CastId = castId;
            SourceId = sourceId;
            TargetId = targetId;
            StartTick = startTick;
            ReleaseTick = releaseTick;
        }

        public int CastId { get; }
        public int SourceId { get; }
        public int TargetId { get; }
        public int StartTick { get; }
        public int ReleaseTick { get; }
    }

    public enum NoteKind
    {
        Damage,
        Blocked,
        Shield,
        Status,
        Executed,
    }

    /// <summary>A few letters that rise from a hero: what the server said happened to it.</summary>
    public readonly struct NoteShow
    {
        internal NoteShow(int targetId, NoteKind kind, string text, int tick)
        {
            TargetId = targetId;
            Kind = kind;
            Text = text;
            Tick = tick;
        }

        public int TargetId { get; }
        public NoteKind Kind { get; }
        public string Text { get; }
        public int Tick { get; }
    }

    /// <summary>
    /// What is going on in the fight, for drawing only. It is made from the server's combat events. It never changes HP, and it
    /// never says that something hit, was blocked or ended before the server did.
    /// </summary>
    public sealed class CastBook
    {
        public const int NoteTicks = 30;

        // Not from the server, but the numbers every player can read about Jinwoo. The practice kit has the same ones.
        internal static readonly HeroDef Kit = JinwooKit.Hero;
        public const double DragonMetresPerTick = 18.0 / Simulation.TicksPerSecond;

        private const float DragonRangeMetres = 15f;
        private const float WallStepMetres = 0.1f;
        private const int FadeTicks = 5;

        private readonly Func<MapPoint, bool> isOpen;
        private readonly List<CastShow> casts = new List<CastShow>();
        private readonly List<ShotShow> shots = new List<ShotShow>();
        private readonly List<WindupShow> windups = new List<WindupShow>();
        private readonly List<NoteShow> notes = new List<NoteShow>();
        private readonly Dictionary<int, int> lastPunch = new Dictionary<int, int>();
        private readonly Dictionary<int, int> lastHit = new Dictionary<int, int>();

        /// <param name="isOpen">Whether a shot can fly over this place. Walls and forest stop the picture of the dragon.</param>
        public CastBook(Func<MapPoint, bool> isOpen) => this.isOpen = isOpen ?? throw new ArgumentNullException(nameof(isOpen));

        public IReadOnlyList<CastShow> Casts => casts;
        public IReadOnlyList<ShotShow> Shots => shots;
        public IReadOnlyList<WindupShow> Windups => windups;
        public IReadOnlyList<NoteShow> Notes => notes;

        /// <summary>The tick of the last blow of this hero, with the basic attack or Q. Far in the past if there was none.</summary>
        public int LastPunch(int entityId) => lastPunch.TryGetValue(entityId, out int tick) ? tick : -1000;

        /// <summary>The tick on which this hero last lost HP. Far in the past if it never did.</summary>
        public int LastHit(int entityId) => lastHit.TryGetValue(entityId, out int tick) ? tick : -1000;

        /// <summary>Tell it every event once, in order.</summary>
        /// <param name="e">From <see cref="Relay.Client.ClientState.TryTakeEvent"/>.</param>
        /// <param name="newest">To know where a hero stands and faces. A hero that is not in it is not drawn casting.</param>
        public void Hear(CombatEventMessage e, SnapshotMessage newest)
        {
            switch (e.Kind)
            {
                case SimEventKind.AttackStarted:
                    windups.RemoveAll(w => w.SourceId == e.SourceId);
                    windups.Add(new WindupShow(e.CastId, e.SourceId, e.TargetId, e.Tick, e.Tick + Kit.Basic.WindupTicks));
                    break;
                case SimEventKind.AttackCancelled:
                    windups.RemoveAll(w => w.CastId == e.CastId);
                    break;
                case SimEventKind.Miss:
                    EndWindup(e);
                    break;
                case SimEventKind.CastStarted:
                    StartCast(e, newest);
                    break;
                case SimEventKind.CastReleased:
                    Release(e, newest);
                    break;
                case SimEventKind.CastCancelled:
                    casts.RemoveAll(c => c.CastId == e.CastId);
                    break;
                case SimEventKind.Damage:
                    EndWindup(e);
                    EndShot(e);
                    lastHit[e.TargetId] = e.Tick;
                    Note(e, NoteKind.Damage, $"-{e.Amount}");
                    break;
                case SimEventKind.Blocked:
                    EndWindup(e);
                    EndShot(e);
                    Note(e, NoteKind.Blocked, $"BLOCKED {e.Amount}");
                    break;
                case SimEventKind.ShieldDamaged:
                    EndWindup(e);
                    EndShot(e);
                    Note(e, NoteKind.Shield, $"shield -{e.Amount}");
                    break;
                case SimEventKind.ShieldGained:
                    Note(e, NoteKind.Shield, $"shield +{e.Amount}");
                    break;
                case SimEventKind.StatusApplied:
                    Note(e, NoteKind.Status, ((StatusKind)e.Amount).ToString().ToUpperInvariant());
                    break;
                case SimEventKind.Executed:
                    EndShot(e);
                    lastHit[e.TargetId] = e.Tick;
                    Note(e, NoteKind.Executed, "EXECUTED");
                    break;
            }

            // Nothing else says that the windup or the cast of a dead hero is over. What it already shot flies on.
            if ((e.Flags & SimEventFlags.Lethal) == 0) return;
            windups.RemoveAll(w => w.SourceId == e.TargetId);
            casts.RemoveAll(c => c.SourceId == e.TargetId);
        }

        /// <summary>Call it every frame, after the events.</summary>
        /// <param name="newest">Null before the first snapshot.</param>
        /// <param name="now"><see cref="ServerClock.Now"/>.</param>
        public void Update(SnapshotMessage newest, double now)
        {
            foreach (var cast in casts)
            {
                if (cast.IsFacingFinal || newest == null || !Interpolation.TryFind(newest, cast.SourceId, out var hero)) continue;
                cast.Facing = Interpolation.Unit(hero.Facing);
                cast.IsFacingFinal = newest.Tick > cast.StartTick;
            }
            casts.RemoveAll(c => now >= c.EndTick);
            shots.RemoveAll(s => now >= s.EndTick);
            // The answer to a windup may be a little late. It is not drawn for ever if none comes.
            windups.RemoveAll(w => now >= w.ReleaseTick + FadeTicks);
            notes.RemoveAll(n => now >= n.Tick + NoteTicks);
        }

        /// <summary>For how many ticks a cast of this ability is drawn.</summary>
        public static int ShownTicks(AbilitySlot slot)
        {
            AbilityDef ability = Kit.Ability(slot);
            int ticks = ability.Guard?.WindowTicks ?? ability.LastEffectTick + 1;
            // The hero is drawn behind the cast, so the trail of a dash has to wait for him.
            return ticks + FadeTicks + (slot == AbilitySlot.E ? ServerClock.DelayTicks : 0);
        }

        private void StartCast(CombatEventMessage e, SnapshotMessage newest)
        {
            var slot = (AbilitySlot)e.Amount;
            // A cast ends the windup before it. W does that on purpose.
            windups.RemoveAll(w => w.SourceId == e.SourceId);
            if (newest == null || !Interpolation.TryFind(newest, e.SourceId, out var hero)) return;
            casts.Add(new CastShow(e.CastId, e.SourceId, slot, e.Tick, e.Tick + ShownTicks(slot))
            {
                Facing = Interpolation.Unit(hero.Facing),
                IsFacingFinal = newest.Tick > e.Tick,
            });
        }

        private void Release(CombatEventMessage e, SnapshotMessage newest)
        {
            CastShow cast = casts.Find(c => c.CastId == e.CastId);
            if (cast != null)
            {
                cast.Releases++;
                cast.LastReleaseTick = e.Tick;
            }
            if (e.Amount == (int)AbilitySlot.Q) lastPunch[e.SourceId] = e.Tick;
            if (e.Amount != (int)AbilitySlot.R) return;
            // The slide is over by now and the direction is locked, so the newest snapshot has both right.
            if (newest == null || !Interpolation.TryFind(newest, e.SourceId, out var hero)) return;
            MapPoint origin = MapPoint.From(hero.Position), facing = Interpolation.Unit(hero.Facing);
            shots.Add(new ShotShow(e.CastId, e.SourceId, origin, facing, e.Tick, e.Tick + FreeWay(origin, facing) / DragonMetresPerTick));
        }

        /// <summary>How far a dragon flies from here over open ground, in metres. Only its centre line counts (ruling R18).</summary>
        public float FreeWay(MapPoint origin, MapPoint facing)
        {
            for (float way = WallStepMetres; way < DragonRangeMetres; way += WallStepMetres)
                if (!isOpen(origin + facing * way)) return way;
            return DragonRangeMetres;
        }

        private void EndWindup(CombatEventMessage e)
        {
            if (windups.RemoveAll(w => w.CastId == e.CastId) > 0) lastPunch[e.SourceId] = e.Tick;
        }

        private void EndShot(CombatEventMessage e)
        {
            // It flies during the tick of the hit.
            foreach (var shot in shots)
                if (shot.CastId == e.CastId) shot.EndTick = Math.Min(shot.EndTick, e.Tick + 1);
        }

        private void Note(CombatEventMessage e, NoteKind kind, string text) => notes.Add(new NoteShow(e.TargetId, kind, text, e.Tick));
    }
}
