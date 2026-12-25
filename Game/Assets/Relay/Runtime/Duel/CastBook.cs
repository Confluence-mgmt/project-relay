using System;
using System.Collections.Generic;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using OwnHero = Relay.Client.OwnHero; // the bots have one too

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
        public int EndTick { get; internal set; }

        /// <summary>True for a cast of the own hero that this client works out itself. Its ticks are those of <see cref="OwnHero.Tick"/>.</summary>
        internal bool IsOwn { get; set; }

        /// <summary>True when the hero came into sight in the middle of it, so that nobody knows when it began.</summary>
        internal bool IsPart { get; set; }

        /// <summary>Where the hero faced when it cast. It does not turn with the hero, who may walk meanwhile (ruling R33).</summary>
        public MapPoint Facing { get; internal set; }

        /// <summary>False as long as no snapshot from after the start was there. Until then the facing may still change.</summary>
        internal bool IsFacingFinal { get; set; }

        /// <summary>How many blows or shots the server said are out.</summary>
        public int Releases { get; internal set; }

        /// <summary>The tick of the last of them.</summary>
        public int LastReleaseTick { get; internal set; }
    }

    /// <summary>A straight shot in the air: a Dragon Kick, or Kite's Thread and Rail.</summary>
    public sealed class ShotShow
    {
        internal ShotShow(int castId, int sourceId, HeroKind hero, ShotDef def, MapPoint origin, MapPoint facing, int startTick, double endTick)
        {
            CastId = castId;
            SourceId = sourceId;
            Hero = hero;
            Def = def;
            Origin = origin;
            Facing = facing;
            StartTick = startTick;
            EndTick = endTick;
        }

        public int CastId { get; }
        public int SourceId { get; }
        public HeroKind Hero { get; }
        public ShotDef Def { get; }
        public MapPoint Origin { get; }
        public MapPoint Facing { get; }
        public int StartTick { get; }
        public double EndTick { get; internal set; }

        /// <summary>Its middle. The way it flies is fixed, see <see cref="Projectile.PositionAt"/>.</summary>
        public MapPoint PositionAt(double tick) =>
            Origin + Facing * (float)(Math.Max(0, tick - StartTick) * CastBook.PerTick(Def.SpeedMmPerSec));
    }

    /// <summary>Somebody whom an assassin can leap to now (<see cref="HeroMark"/>).</summary>
    public readonly struct MarkShow
    {
        internal MarkShow(int sourceId, int targetId, int endTick)
        {
            SourceId = sourceId;
            TargetId = targetId;
            EndTick = endTick;
        }

        /// <summary><see cref="EntityIds.None"/> when he who did it is not seen.</summary>
        public int SourceId { get; }

        public int TargetId { get; }
        public int EndTick { get; }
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

    /// <summary>A basic attack that has just left the bow.</summary>
    public readonly struct ArrowShow
    {
        internal ArrowShow(int sourceId, int targetId, float metresPerTick)
        {
            SourceId = sourceId;
            TargetId = targetId;
            MetresPerTick = metresPerTick;
        }

        public int SourceId { get; }
        public int TargetId { get; }
        public float MetresPerTick { get; }
    }

    public enum NoteKind
    {
        Damage,
        Blocked,
        Shield,
        Status,
        Executed,
        Healed,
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
    /// never says that something hit or was blocked before the server did.
    /// <para>What the own hero does with its body, its windup, its walk through Q and its dash, starts at once
    /// (<see cref="FollowOwn"/>), and the server's word for the same thing does not start it again.</para>
    /// </summary>
    public sealed class CastBook
    {
        public const int NoteTicks = 30;

        // Half the width of the dragon, a body, and what both move in a snapshot or two.
        private const float HitReachMetres = 3f;
        private const float WallStepMetres = 0.1f;
        private const int FadeTicks = 5;

        // The server may start the same thing a little earlier or later than was guessed. Two dashes are nine ticks apart at least.
        private const int SameTicks = 8;

        private readonly Func<MapPoint, bool> isOpen;
        private readonly Func<int, HeroDef> kitOf;
        private readonly Queue<ArrowShow> arrows = new Queue<ArrowShow>();
        private readonly Dictionary<int, int> lastArrow = new Dictionary<int, int>(); // by who shot it, the number of the attack
        private readonly List<CastShow> casts = new List<CastShow>();
        private readonly List<ShotShow> shots = new List<ShotShow>();
        private readonly List<WindupShow> windups = new List<WindupShow>();
        private readonly List<MarkShow> marks = new List<MarkShow>();
        private readonly List<NoteShow> notes = new List<NoteShow>();
        private readonly List<CombatEventMessage> early = new List<CombatEventMessage>(); // of heroes that no snapshot shows yet
        private readonly Dictionary<int, int> lastEnded = new Dictionary<int, int>(); // the newest attack or cast that is known to be over
        private readonly Dictionary<int, int> lastPunch = new Dictionary<int, int>();
        private readonly Dictionary<int, int> lastHit = new Dictionary<int, int>();

        private int ownId, ownNumber;
        private readonly PictureClock ownClock = new PictureClock();
        private double ownNow;
        private CastShow ownCast;
        private int ownCastStart;
        private bool isOwnCasting, isOwnWinding;
        private WindupShow? ownWindup;

        /// <param name="isOpen">Whether a shot can fly over this place. Walls and forest stop the picture of the dragon.</param>
        /// <param name="kitOf">The numbers of a hero, by his id, which every player can read. Null: all are Jinwoo.</param>
        public CastBook(Func<MapPoint, bool> isOpen, Func<int, HeroDef> kitOf = null)
        {
            this.isOpen = isOpen ?? throw new ArgumentNullException(nameof(isOpen));
            this.kitOf = kitOf ?? (_ => HeroKit.Guess);
        }

        public HeroDef KitOf(int entityId) => kitOf(entityId);

        public IReadOnlyList<CastShow> Casts => casts;
        public IReadOnlyList<ShotShow> Shots => shots;
        public IReadOnlyList<WindupShow> Windups => windups;
        public IReadOnlyList<MarkShow> Marks => marks;
        public IReadOnlyList<NoteShow> Notes => notes;

        /// <summary>Basic attacks of archers, as they leave. Each comes out once. Whether one hits, only the HP says.</summary>
        public bool TryTakeArrow(out ArrowShow arrow) => arrows.TryDequeue(out arrow);

        internal static double PerTick(int mmPerSec) => mmPerSec / 1000.0 / Simulation.TicksPerSecond;

        /// <summary>The tick of the last blow of this hero, with the basic attack or Q. Far in the past if there was none.</summary>
        public int LastPunch(int entityId) => lastPunch.TryGetValue(entityId, out int tick) ? tick : -1000;

        /// <summary>The tick on which this hero last lost HP. Far in the past if it never did.</summary>
        public int LastHit(int entityId) => lastHit.TryGetValue(entityId, out int tick) ? tick : -1000;

        /// <summary>The time to draw a cast by: <paramref name="now"/>, or for what the own hero does the time it lives in.</summary>
        public double TimeOf(CastShow cast, double now) => cast.IsOwn ? ownNow : now;

        /// <summary>The same for the windups and blows of a hero.</summary>
        public double TimeOf(int entityId, double now) => entityId == ownId ? ownNow : now;

        /// <summary>
        /// Takes the windup and the cast of the own hero from what this client worked out. Call it every frame, before the events.
        /// A guard is instant and never in there: only the server shows that one.
        /// </summary>
        /// <param name="heroId">The own one.</param>
        /// <param name="own">Null for a client without the rules. Then everything comes from the server's events.</param>
        /// <param name="seconds">Since the last frame. What has begun runs out by it when the own hero's time stands still.</param>
        public void FollowOwn(int heroId, OwnHero own, double seconds)
        {
            if (own == null || !own.IsKnown) return;
            ownId = heroId;
            ownClock.Follow(own.Tick, seconds);
            ownNow = ownClock.Now;
            FollowCast(own.Cast);
            FollowWindup(own.Windup);
        }

        private void FollowCast(OwnCast? running)
        {
            if (running is OwnCast cast)
            {
                bool isSame = ownCast != null && ownCast.Slot == cast.Slot && Math.Abs(cast.StartTick - ownCastStart) <= SameTicks;
                if (!isSame)
                {
                    DropUnfinishedCast(cast.StartTick);
                    int shown = ShownTicks(cast.Slot, Mine) - (cast.Slot == AbilitySlot.E ? ServerClock.DelayTicks : 0);
                    ownCast = new CastShow(--ownNumber, ownId, cast.Slot, cast.StartTick, cast.StartTick + shown) { IsOwn = true, IsFacingFinal = true };
                    casts.Add(ownCast);
                }
                ownCastStart = cast.StartTick;
                ownCast.Facing = Interpolation.Unit(cast.Aim);
                isOwnCasting = true;
            }
            else
            {
                DropUnfinishedCast(ownNow);
                isOwnCasting = false;
            }

            // His blows swing when the rules say so. Whether one hits anybody, only the server says.
            if (ownCast == null || !(Mine.Ability(ownCast.Slot).Strikes is StrikeDef strikes)) return;
            StrikeDef? last = Mine.Ability(ownCast.Slot).Finisher;
            int swings = 0;
            for (int tick = 0; tick <= ownNow - ownCast.StartTick && tick <= Mine.Ability(ownCast.Slot).LastEffectTick; tick++)
            {
                if (!strikes.LandsOn(tick) && last?.LandsOn(tick) != true) continue;
                if (++swings <= ownCast.Releases) continue;
                ownCast.Releases = swings;
                ownCast.LastReleaseTick = lastPunch[ownId] = ownCast.StartTick + tick;
            }
        }

        // Refused, or ended by a stun. One that is over by itself fades away.
        private void DropUnfinishedCast(double at)
        {
            if (ownCast == null || !isOwnCasting || at >= ownCastStart + Mine.Ability(ownCast.Slot).ControlTick - 1) return;
            casts.Remove(ownCast);
            ownCast = null;
        }

        private void FollowWindup(OwnWindup? running)
        {
            windups.RemoveWhere(ownId, static (w, own) => w.SourceId == own);
            if (running is OwnWindup next)
            {
                bool isSame = ownWindup is WindupShow old && Math.Abs(next.StartTick - old.StartTick) <= Mine.Basic.WindupTicks;
                // The blow is out here, and the server is a tick or two later. It does not wind up twice.
                if (isSame && !isOwnWinding) return;
                if (!isSame) ownWindup = new WindupShow(--ownNumber, ownId, next.TargetId, next.StartTick, next.ReleaseTick);
                isOwnWinding = true;
                windups.Add(ownWindup.Value);
                return;
            }
            if (!isOwnWinding) return;
            isOwnWinding = false;
            if (ownNow >= ownWindup.Value.ReleaseTick - 1)
            {
                lastPunch[ownId] = ownWindup.Value.ReleaseTick;
                Shoot(ownWindup.Value);
            }
            else ownWindup = null; // cancelled
        }

        /// <summary>True for what <see cref="FollowOwn"/> already shows.</summary>
        private bool IsFollowed(CombatEventMessage e) => ownId != 0 && e.SourceId == ownId && Mine.Ability((AbilitySlot)e.Amount)?.ControlTick > 0;

        private HeroDef Mine => kitOf(ownId);

        /// <summary>Tell it every event once, in order.</summary>
        /// <param name="e">From <see cref="Relay.Client.ClientState.TryTakeEvent"/>.</param>
        /// <param name="newest">To know where a hero stands and faces. A hero that is not in it is not drawn casting.</param>
        public void Hear(CombatEventMessage e, SnapshotMessage newest)
        {
            ShowEarly(newest);
            switch (e.Kind)
            {
                case SimEventKind.AttackStarted:
                    if (e.SourceId == ownId) break;
                    windups.RemoveAll(w => w.SourceId == e.SourceId);
                    windups.Add(new WindupShow(e.CastId, e.SourceId, e.TargetId, e.Tick, e.Tick + kitOf(e.SourceId).Basic.WindupTicks));
                    break;
                case SimEventKind.AttackCancelled:
                    windups.RemoveAll(w => w.CastId == e.CastId);
                    NoteEnd(e.SourceId, e.CastId);
                    break;
                case SimEventKind.Miss:
                    EndWindup(e);
                    break;
                case SimEventKind.CastStarted:
                case SimEventKind.CastReleased:
                    // Someone who steps out of brush with a cast is in the next snapshot, and the event may be faster.
                    if (IsIn(newest, e.SourceId)) ShowCast(e, newest);
                    else early.Add(e);
                    break;
                case SimEventKind.CastCancelled:
                    early.RemoveAll(c => c.CastId == e.CastId);
                    casts.RemoveAll(c => c.CastId == e.CastId);
                    break;
                case SimEventKind.Damage:
                    EndWindup(e);
                    EndShot(e, newest);
                    lastHit[e.TargetId] = e.Tick;
                    Note(e, NoteKind.Damage, $"-{e.Amount}");
                    break;
                case SimEventKind.Blocked:
                    EndWindup(e);
                    EndShot(e, newest);
                    Note(e, NoteKind.Blocked, $"BLOCKED {e.Amount}");
                    break;
                case SimEventKind.ShieldDamaged:
                    EndWindup(e);
                    EndShot(e, newest);
                    Note(e, NoteKind.Shield, $"shield -{e.Amount}");
                    break;
                case SimEventKind.ShieldGained:
                    Note(e, NoteKind.Shield, $"shield +{e.Amount}");
                    break;
                case SimEventKind.HealthGained:
                    Note(e, NoteKind.Healed, $"+{e.Amount}");
                    break;
                case SimEventKind.StatusApplied:
                    Note(e, NoteKind.Status, ((StatusKind)e.Amount).ToString().ToUpperInvariant());
                    break;
                case SimEventKind.Marked:
                    // One for each source, and the new one is in place of the old.
                    marks.RemoveAll(m => m.SourceId == e.SourceId && e.SourceId != EntityIds.None);
                    marks.Add(new MarkShow(e.SourceId, e.TargetId, e.Tick + e.Amount));
                    Note(e, NoteKind.Status, "MARKED");
                    break;
                case SimEventKind.Executed:
                    EndShot(e, newest);
                    lastHit[e.TargetId] = e.Tick;
                    Note(e, NoteKind.Executed, "EXECUTED");
                    break;
            }

            // Nothing else says that the windup or the cast of a dead hero is over. What it already shot flies on.
            if ((e.Flags & SimEventFlags.Lethal) == 0) return;
            marks.RemoveAll(m => m.SourceId == e.TargetId || m.TargetId == e.TargetId);
            foreach (var windup in windups)
                if (windup.SourceId == e.TargetId) NoteEnd(windup.SourceId, windup.CastId);
            windups.RemoveAll(w => w.SourceId == e.TargetId);
            casts.RemoveAll(c => c.SourceId == e.TargetId && !c.IsOwn); // the own one ends with the snapshot that says so
            early.RemoveAll(c => c.SourceId == e.TargetId);
        }

        /// <summary>Call it every frame, after the events.</summary>
        /// <param name="newest">Null before the first snapshot.</param>
        /// <param name="now">A <see cref="PictureClock"/> behind <see cref="ServerClock.Now"/>.</param>
        public void Update(SnapshotMessage newest, double now)
        {
            ShowEarly(newest);
            if (newest != null)
            {
                // The server does not say how the cast of a hero ends that is out of sight. It is not there when he comes back.
                casts.RemoveWhere(newest, static (c, told) => told.Tick > c.StartTick && !IsIn(told, c.SourceId));
                windups.RemoveWhere(newest, static (w, told) => told.Tick > w.StartTick && !IsIn(told, w.SourceId));
                for (int i = 0; i < newest.Heroes.Count; i++)
                    if (newest.Heroes[i].EntityId != ownId) SeeWindup(newest.Heroes[i]);
            }
            foreach (var windup in windups)
                if (windup.SourceId != ownId && now >= windup.ReleaseTick) Shoot(windup);
            foreach (var cast in casts)
            {
                if (cast.IsFacingFinal || newest == null || !Interpolation.TryFind(newest, cast.SourceId, out var hero)) continue;
                cast.Facing = Interpolation.Unit(hero.Facing);
                cast.IsFacingFinal = newest.Tick > cast.StartTick;
            }
            casts.RemoveWhere((Book: this, Now: now), static (c, at) => at.Book.TimeOf(c, at.Now) >= c.EndTick);
            shots.RemoveWhere(now, static (s, at) => at >= s.EndTick);
            marks.RemoveWhere(now, static (m, at) => at >= m.EndTick);
            // The answer to a windup may be a little late. It is not drawn for ever if none comes.
            windups.RemoveWhere((Book: this, Now: now), static (w, at) => at.Book.TimeOf(w.SourceId, at.Now) >= w.ReleaseTick + FadeTicks);
            notes.RemoveWhere(now, static (n, at) => at >= n.Tick + NoteTicks);
        }

        private void Shoot(in WindupShow windup)
        {
            int speed = kitOf(windup.SourceId).Basic.ProjectileSpeedMmPerSec;
            if (speed == 0 || lastArrow.TryGetValue(windup.SourceId, out int shot) && shot == windup.CastId) return;
            lastArrow[windup.SourceId] = windup.CastId;
            lastPunch[windup.SourceId] = windup.ReleaseTick;
            arrows.Enqueue(new ArrowShow(windup.SourceId, windup.TargetId, (float)PerTick(speed)));
        }

        /// <summary>For how many ticks a cast of this ability is drawn.</summary>
        /// <param name="kit">Whose. Null: Jinwoo's.</param>
        public static int ShownTicks(AbilitySlot slot, HeroDef kit = null)
        {
            AbilityDef ability = (kit ?? HeroKit.Guess).Ability(slot);
            int ticks = ability.Guard is GuardDef guard ? guard.WindowTicks : ability.LastEffectTick + 1;
            // The hero is drawn behind the cast, so the trail of a dash has to wait for him.
            return ticks + FadeTicks + (slot == AbilitySlot.E ? ServerClock.DelayTicks : 0);
        }

        private static bool IsIn(SnapshotMessage newest, int entityId) => newest != null && Interpolation.TryFind(newest, entityId, out _);

        private void NoteEnd(int entityId, int castId)
        {
            if (!lastEnded.TryGetValue(entityId, out int last) || last < castId) lastEnded[entityId] = castId;
        }

        /// <summary>The snapshot after an event says whether its hero is in sight.</summary>
        private void ShowEarly(SnapshotMessage newest)
        {
            if (newest == null || early.Count == 0) return;
            foreach (var e in early)
                if (newest.Tick > e.Tick && IsIn(newest, e.SourceId)) ShowCast(e, newest);
            early.RemoveWhere(newest.Tick, static (e, tick) => tick > e.Tick);
        }

        private void ShowCast(CombatEventMessage e, SnapshotMessage newest)
        {
            if (e.Kind == SimEventKind.CastStarted && IsFollowed(e)) return;
            if (e.Kind == SimEventKind.CastStarted) StartCast(e, newest);
            else Release(e, newest);
        }

        /// <summary>The snapshot knows better when a blow falls (SPEC section 21), and it knows of windups that began out of sight.</summary>
        private void SeeWindup(HeroSnapshot hero)
        {
            if (!(hero.Windup is WindupSnapshot seen)) return;
            // The numbers only go up. An event that ended it is faster than the snapshot that still has it.
            if (lastEnded.TryGetValue(hero.EntityId, out int ended) && ended >= seen.CastId) return;
            windups.RemoveWhere((hero.EntityId, seen.CastId), static (w, told) => w.SourceId == told.EntityId && w.CastId <= told.CastId);
            for (int i = 0; i < windups.Count; i++)
                if (windups[i].SourceId == hero.EntityId) return;
            windups.Add(new WindupShow(seen.CastId, hero.EntityId, seen.TargetId, seen.StartTick, seen.ReleaseTick));
        }

        private void StartCast(CombatEventMessage e, SnapshotMessage newest)
        {
            var slot = (AbilitySlot)e.Amount;
            // A cast ends the windup before it. W does that on purpose.
            windups.RemoveAll(w => w.SourceId == e.SourceId);
            NoteEnd(e.SourceId, e.CastId);
            if (!Interpolation.TryFind(newest, e.SourceId, out var hero)) return;
            casts.Add(new CastShow(e.CastId, e.SourceId, slot, e.Tick, e.Tick + ShownTicks(slot, kitOf(e.SourceId)))
            {
                Facing = Interpolation.Unit(hero.Facing),
                IsFacingFinal = newest.Tick > e.Tick,
            });
        }

        private void Release(CombatEventMessage e, SnapshotMessage newest)
        {
            AbilityDef ability = kitOf(e.SourceId).Ability((AbilitySlot)e.Amount);
            if (ability == null || !Interpolation.TryFind(newest, e.SourceId, out var hero)) return;
            if (IsFollowed(e) && ability.Strikes.HasValue) return;
            CastShow cast = IsFollowed(e) ? casts.FindLast(c => c.IsOwn && c.Slot == (AbilitySlot)e.Amount) : casts.Find(c => c.CastId == e.CastId);
            if (cast == null && ability.Strikes.HasValue)
            {
                cast = new CastShow(e.CastId, e.SourceId, (AbilitySlot)e.Amount, e.Tick, e.Tick) { Facing = Interpolation.Unit(hero.Facing), IsPart = true };
                casts.Add(cast);
            }
            if (cast != null)
            {
                // Each blow shows himself again (ruling R39), so it lasts until the next one is due.
                if (cast.IsPart) cast.EndTick = e.Tick + ability.Strikes.Value.EveryTicks + FadeTicks;
                cast.Releases++;
                cast.LastReleaseTick = e.Tick;
            }
            if (e.Amount == (int)AbilitySlot.Q) lastPunch[e.SourceId] = e.Tick;
            if (!(ability.Shot is ShotDef def)) return;
            // The slide is over by now and the direction is locked, so the newest snapshot has both right.
            MapPoint origin = MapPoint.From(hero.Position), facing = Interpolation.Unit(hero.Facing);
            shots.Add(new ShotShow(e.CastId, e.SourceId, HeroKit.KindOf(kitOf(e.SourceId)), def, origin, facing, e.Tick, e.Tick + FreeWay(origin, facing, def.RangeMm) / PerTick(def.SpeedMmPerSec)));
        }

        /// <summary>How far a shot flies from here over open ground, in metres. Only its centre line counts (ruling R18).</summary>
        /// <param name="rangeMm">As far as a dragon, unless something else is said.</param>
        public float FreeWay(MapPoint origin, MapPoint facing, int rangeMm = 15_000)
        {
            float range = rangeMm / 1000f;
            for (float way = WallStepMetres; way < range; way += WallStepMetres)
                if (!isOpen(origin + facing * way)) return way;
            return range;
        }

        private void EndWindup(CombatEventMessage e)
        {
            if (e.SourceId == EntityIds.None || e.SourceId == ownId) return; // someone out of sight, or followed
            if (windups.RemoveAll(w => w.CastId == e.CastId) > 0) lastPunch[e.SourceId] = e.Tick;
            NoteEnd(e.SourceId, e.CastId);
        }

        private void EndShot(CombatEventMessage e, SnapshotMessage newest)
        {
            // It flies during the tick of the hit.
            foreach (var shot in shots)
                if (!shot.Def.Pierces && (shot.CastId == e.CastId || IsLikely(shot))) shot.EndTick = Math.Min(shot.EndTick, e.Tick + 1);

            // When its caster has gone out of sight the hit has no name. Then the place tells.
            bool IsLikely(ShotShow shot) => e.SourceId == EntityIds.None && !IsIn(newest, shot.SourceId)
                && newest != null && Interpolation.TryFind(newest, e.TargetId, out var target)
                && (MapPoint.From(target.Position) - shot.PositionAt(e.Tick + 1)).Length <= HitReachMetres;
        }

        private void Note(CombatEventMessage e, NoteKind kind, string text) => notes.Add(new NoteShow(e.TargetId, kind, text, e.Tick));
    }
}
