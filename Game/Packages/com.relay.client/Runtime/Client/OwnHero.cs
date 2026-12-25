using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client
{
    /// <summary>
    /// The own hero as it should be drawn: it answers to an order on the next tick and does not wait for the server. This is the
    /// one place to ask for its place and facing. Everybody else is drawn from <see cref="ClientState.Recent"/>, units too.
    /// <para>It plays the real rules on a small world of its own that holds only what the newest snapshot says. With every
    /// snapshot it starts again from there and repeats the orders the server has not answered. A small error glides away, a
    /// large one is corrected at once. Only the picture glides: steps, aim and reach are worked out at the true place from the first moment.</para>
    /// <para>It has no HP, cooldowns, hits or blocks on purpose. Those come from <see cref="ClientState"/> and nowhere else.</para>
    /// </summary>
    public sealed class OwnHero
    {
        /// <summary>SPEC section 21: an error of this much or more counts as a mistake, however it is drawn.</summary>
        public const int SnapMm = 500;

        /// <summary>
        /// He is never drawn further off than this (docs/design/PING.md, ticket B). It is two steps of the fastest dash: one that began a tick
        /// earlier or later at the server is a slide and no hop.
        /// </summary>
        public const int HopMm = 1_300;

        /// <summary>An error is gone after this time, one of <see cref="SnapMm"/> or more after the longer one.</summary>
        public const int SmoothMs = 100, LongSmoothMs = 200;

        /// <summary>It waits when the server is silent for so long. Otherwise a lost connection would look like a good walk.</summary>
        public const int MaxAheadTicks = 20;

        private const int SameStartTicks = 4;

        /// <summary>
        /// Percent of a hero's own speed. The snapshots do not say whether another hero casts, so whoever is faster than this dashes. It must be above
        /// every speed bonus (Kite's Turn gives 25%) and below every dash, also when only its first step is in the two ticks between two snapshots
        /// (Kite's Vault: 475 mm, and 130% of her speed is 468).
        /// <para>So check every new hero here: one with a speed bonus of 30% or more, or with a shorter or slower dash than that, does not fit this limit.
        /// Then the snapshots must say who casts.</para>
        /// </summary>
        private const int FastestWalkPercent = 130;

        private const int WaysKept = 64; // more than it can ever be ahead
        private const int LongestKept = 16; // longer ones are made anew

        private readonly OwnHeroRules _rules;
        private readonly Action _goOn; // made once: it runs on every frame
        private WorldState _world = null!; // these three by Play
        private ShownUnits _units = null!;
        private Simulation _simulation = null!;
        private readonly LeadClock _clock = new LeadClock();
        private readonly List<OwnOrder> _orders = new List<OwnOrder>(); // oldest first
        private readonly Way[] _ways = Enumerable.Range(0, WaysKept).Select(_ => new Way()).ToArray();
        private readonly Vec2[][] _routes = Lengths<Vec2>(); // for his route after a snapshot, by length, so that nothing new is made
        private readonly Status[][] _statuses = Lengths<Status>(); // the same
        private readonly List<StampedCommand> _commands = new List<StampedCommand>();
        private readonly Dash?[] _dashes = new Dash?[WorldState.SeatCount]; // of the others, by seat

        private SnapshotMessage? _newest;
        private int _seat, _sequence;
        private int _targetId; // of the last attack order that the server has read, by its number in the snapshots
        private Vec2? _targetSeenAt;
        private bool _isOver, _isPaused;
        private Kept? _kept; // one of the next two, so that no cast makes a new one
        private readonly Kept _first = new Kept(), _second = new Kept();
        private Kept _spare;
        private OwnOrder? _pressedF; // the last time. It is no order here: whether it does anything, only the server says
        private Vec2 _before; // where it stood when the last tick began. It is drawn between that and where it stands now
        private readonly List<Slide> _slides = new List<Slide>(); // what is left of them together is how far the drawn place is from the right one
        private long _nowMs;
        private int? _castStart, _windupStart; // as they were first shown

        internal OwnHero(OwnHeroRules rules)
        {
            _rules = rules;
            _spare = _first;
            _goOn = () =>
            {
                _clock.Run(ClockOf(_nowMs), _newest!.Tick + MaxAheadTicks);
                CatchUp();
            };
            Play(rules.Heroes);
        }

        /// <summary>Starts with these heroes, one per seat. Only before the first snapshot is taken.</summary>
        internal void Play(IReadOnlyList<HeroDef> heroes)
        {
            _world = new WorldState(0, heroes);
            var none = new NoOutcomes();
            var stages = new StageSet { Combat = none, Casting = none, Projectiles = none, Recall = none, Lanes = none, Camps = none, Smith = none, Economy = none, Ending = none };
            // Only on tick 0 the structures and camps of the map would be put here. No snapshot has said anything of them.
            _world.Tick = 1;
            _units = new ShownUnits(_world, _rules.Map?.Field);
            _simulation = new Simulation(_world, stages, _rules.Map) { IsTickReused = true };
        }

        /// <summary>False before the first snapshot. Then nothing else here means anything.</summary>
        public bool IsKnown => _newest != null;

        /// <summary>Where to draw it now, in whole millimetres.</summary>
        public Vec2 Position => _isPaused ? Told.Position : Exact() + Offset();

        /// <summary>Where to draw it looking now, as long as <see cref="Direction.Scale"/>. It turns at once, as in the rules.</summary>
        public Vec2 Facing => _isPaused ? Told.Facing : new Vec2(Me.Facing.X, Me.Facing.Y);

        /// <summary>
        /// The server tick that is drawn, with its fraction. It is ahead of the newest snapshot, by about the time an order takes
        /// there and an answer takes back. The ticks of <see cref="Windup"/> and <see cref="Cast"/> are on this scale.
        /// </summary>
        public double Tick => _clock.Now;

        /// <summary>The basic attack to draw winding up. Null when there is none.</summary>
        public OwnWindup? Windup => !_isPaused && Me.Windup is AttackWindup w && _windupStart is int start ? new OwnWindup(NameOf(w.TargetId), start, start + Me.Def.Basic.WindupTicks) : (OwnWindup?)null;

        /// <summary>The cast to draw. Null when there is none.</summary>
        public OwnCast? Cast => !_isPaused && Me.Cast is ActiveCast c && _castStart is int start ? new OwnCast(c.Slot, start, new Vec2(c.Aim.X, c.Aim.Y)) : (OwnCast?)null;

        /// <summary>How often the server put it elsewhere.</summary>
        public int Corrections { get; private set; }

        /// <summary>How many of them were half a metre or more, see <see cref="OwnCorrection.IsSnap"/>.</summary>
        public int Snaps { get; private set; }

        /// <summary>How often he was put there at once, because he would have been drawn too far off.</summary>
        public int Hops { get; private set; }

        /// <summary>For each correction, for measuring.</summary>
        public event Action<OwnCorrection>? Corrected;

        /// <summary>
        /// False after something went wrong in here. Then the hero is where the server says, without a windup or cast, and the match goes on.
        /// The next snapshot starts it again.
        /// </summary>
        public bool IsPredicting => _newest != null && !_isPaused;

        /// <summary>How often that happened. It should never be more than 0, so tell the log.</summary>
        public int Faults { get; private set; }

        /// <summary>The last time. Null when it never did.</summary>
        public Exception? LastFault { get; private set; }

        /// <summary>Where he is at the drawn moment as far as this client knows, without any glide. Skills are aimed from here.</summary>
        internal Vec2 TruePlace => _isPaused ? Told.Position : Exact();

        private HeroState Me => _world.Heroes[_seat];

        // What the server said last. Only when it said anything.
        private HeroSnapshot Told => _newest!.Find(_seat + 1)!.Value;

        /// <summary>
        /// Orders are carried out here when a tick begins, so that is also the moment to send them: then they all take equally long.
        /// Null while no tick begins.
        /// </summary>
        internal int? SendTick => _isOver || _isPaused || _newest == null || _newest.Tick == 0 ? (int?)null : _world.Tick;

        internal void HeardJoinAnswer(double roundTripTicks) => _clock.HeardRoundTrip(roundTripTicks);

        internal void Give(OwnOrder order)
        {
            order.Tick = _world.Tick;
            if (_newest != null) order.TargetPlace = PlaceOf(_newest, order.TargetId);
            _orders.Add(order);
        }

        /// <summary>The server may take away a skill that waits because of it.</summary>
        internal void PressF(OwnOrder order) => _pressedF = order;

        /// <summary>It was replaced before it was sent.</summary>
        internal void Withdraw(OwnOrder order) => _orders.Remove(order);

        internal void Hear(OrderRefusedMessage refused)
        {
            if (_kept?.Order.Sequence == refused.Sequence) _kept = null;
            // It usually comes before the snapshot that has read the order, and that one cannot tell a press just in time from one a tick too early.
            foreach (var order in _orders)
                if (order.Sequence == refused.Sequence) order.IsRefused = true;
        }

        /// <summary>The match has ended. What is drawn is what the server said last.</summary>
        internal void Finish()
        {
            if (_isOver || _newest == null) return;
            _isOver = true;
            Vec2 drawn = Position;
            _orders.Clear();
            Safely(() =>
            {
                Load(_newest);
                _slides.Clear();
                TryGlide(drawn - Exact());
            });
        }

        /// <summary>Goes on to this moment. Call it before anything that arrived is handed in.</summary>
        internal void Advance(long nowMs)
        {
            _nowMs = nowMs;
            DropFinishedSlides();
            if (_isOver || _isPaused || _newest == null || _newest.Tick == 0) return;
            Safely(_goOn);
        }

        /// <summary>A guess is never worth the match. Whatever goes wrong in one ends here.</summary>
        private void Safely(Action guess)
        {
            try
            {
                guess();
            }
            catch (Exception e)
            {
                Pause(e);
            }
        }

        private void Pause(Exception why)
        {
            _isPaused = true;
            Faults++;
            LastFault = why;
        }

        /// <param name="snapshot">Full, and newer than the one before.</param>
        /// <param name="seat">Of this player.</param>
        internal void Take(SnapshotMessage snapshot, int seat)
        {
            if (_isOver || snapshot.Find(seat + 1) == null) return;
            var earlier = _newest;
            bool wasPaused = _isPaused;
            _seat = seat;
            _newest = snapshot;
            _isPaused = false;
            OwnCorrection? correction = null;
            try // as Safely, but without a lambda, which would be a new object for each snapshot
            {
                correction = StartAgain(snapshot, earlier, wasPaused);
            }
            catch (Exception e)
            {
                Pause(e);
            }
            if (correction.HasValue) Corrected?.Invoke(correction.Value);
        }

        private OwnCorrection? StartAgain(SnapshotMessage snapshot, SnapshotMessage? earlier, bool wasPaused)
        {
            if (snapshot.Tick > MatchReplay.MaxTicks) throw new InvalidOperationException($"No match has a tick {snapshot.Tick}.");
            bool wasRunning = earlier?.Tick > 0 && !wasPaused;
            bool isBackToLife = Told.Hp > 0 && earlier?.Find(_seat + 1)?.Hp == 0;
            // The jump home is no error, and nothing to glide. Who still presses the button then has a new recall running already.
            bool isHome = earlier?.Find(_seat + 1) is HeroSnapshot was && was.RecallStartTick.HasValue && was.RecallStartTick != Told.RecallStartTick
                && !Ranges.InRange(was.Position, Told.Position, TickData.TeleportMm);
            Vec2 drawn = wasRunning ? Exact() : default;

            double clock = ClockOf(_nowMs);
            if (snapshot.Tick > 0) _clock.HeardSnapshot(clock, snapshot.Tick);
            HearAnswers(snapshot, earlier);
            _targetSeenAt = PlaceOf(snapshot, _targetId) ?? _targetSeenAt;

            if (snapshot.Tick == 0)
            {
                Load(snapshot);
                return null;
            }
            _clock.JumpIfFarOff(clock, snapshot.Tick, isForced: !wasRunning);
            Load(snapshot);
            LetOthersGoOn(snapshot, earlier);
            CatchUp();

            if (!wasRunning || isBackToLife || isHome)
            {
                _slides.Clear();
                return null;
            }
            Vec2 error = drawn - Exact();
            if (error == default) return null;
            Corrections++;
            bool isHop = !TryGlide(error);
            if (isHop) Hops++;
            var correction = new OwnCorrection(snapshot.Tick, (int)error.Length, isHop);
            if (correction.IsSnap) Snaps++;
            return correction;
        }

        // The client's own clock, in ticks from any starting point.
        internal static double ClockOf(long ms) => ms * (double)Simulation.TicksPerSecond / 1000;

        /// <summary>
        /// He is drawn where he was, and slides from there to where he belongs. What is left of earlier errors counts too: when all of it together is
        /// more than <see cref="HopMm"/>, nothing slides any more, and he is there at once. That is false.
        /// </summary>
        private bool TryGlide(Vec2 error)
        {
            if ((Offset() + error).LengthSquared > (long)HopMm * HopMm)
            {
                _slides.Clear();
                return false;
            }
            _slides.Add(new Slide(error, _nowMs, error.LengthSquared >= (long)SnapMm * SnapMm ? LongSmoothMs : SmoothMs));
            return true;
        }

        private Vec2 Offset()
        {
            Vec2 sum = default;
            foreach (var slide in _slides) sum += slide.LeftAt(_nowMs);
            // A small error that takes something off a large one is gone first, and then the rest alone can be longer than the limit.
            long squared = sum.LengthSquared;
            if (squared <= (long)HopMm * HopMm) return sum;
            double part = HopMm / Math.Sqrt(squared);
            return new Vec2((int)(sum.X * part), (int)(sum.Y * part));
        }

        // On every frame, so without anything new.
        private void DropFinishedSlides()
        {
            for (int i = _slides.Count - 1; i >= 0; i--)
                if (_slides[i].EndMs <= _nowMs) _slides.RemoveAt(i);
        }

        /// <summary>The place the rules give for this moment, between two ticks.</summary>
        private Vec2 Exact()
        {
            double part = Math.Max(0, Math.Min(1, _clock.Now - (_world.Tick - 1)));
            Vec2 way = Me.Position - _before;
            return _before + new Vec2((int)Math.Round(way.X * part), (int)Math.Round(way.Y * part));
        }

        // One tick further than what is drawn, so that there is always something to draw towards.
        private void CatchUp()
        {
            while (_world.Tick <= _clock.Now) Step();
            _castStart = Shown(_castStart, Me.Cast?.StartTick);
            _windupStart = Shown(_windupStart, Me.Windup?.StartTick);
        }

        // The same one, only begun a little sooner or later than expected. No two of a kind begin so close to each other.
        private static int? Shown(int? shown, int? start) => shown is int a && start is int b && Math.Abs(a - b) <= SameStartTicks ? shown : start;

        private void Step()
        {
            _commands.Clear();
            foreach (var order in _orders)
            {
                if (order.IsDone || order.Tick > _world.Tick) continue;
                order.IsDone = true;
                if (order.Sequence == 0) order.SentAt = ClockOf(_nowMs);
                // As the server: someone who is not seen is nobody.
                int target = Math.Max(IdOf(order.TargetId), EntityIds.None);
                _commands.Add(new StampedCommand(_world.Tick, new Command(_seat, ++_sequence, 0, order.Verb, target, order.Aim.X, order.Aim.Y)));
            }
            _before = Me.Position;
            _simulation.Step(_commands);
            _ways[_world.Tick % WaysKept].Remember(_world.Tick, Me);
        }

        /// <summary>Lets go of the orders the server has read, and learns from when it did.</summary>
        private void HearAnswers(SnapshotMessage snapshot, SnapshotMessage? earlier)
        {
            int answered = 0;
            foreach (var order in _orders)
            {
                if (order.Sequence == 0 || order.Sequence > snapshot.LastSequence) break;
                answered++;
                // The snapshot before did not know it yet, so it was carried out in between.
                if (order.SentAt is double sentAt && earlier?.Tick > 0) _clock.HeardAnswer(sentAt, earlier.Tick, snapshot.Tick);

                if (order.Verb == Verb.AttackTarget) (_targetId, _targetSeenAt) = (order.TargetId, order.TargetPlace);
                else if (order.Verb != Verb.Move) Read(order, earlier?.Tick ?? 0, snapshot);
            }
            _orders.RemoveRange(0, answered);
            if (snapshot.Own!.OrderTargetId != EntityIds.None) _targetId = snapshot.Own.OrderTargetId;
            if (_kept != null && (!Waits(_kept, snapshot) || IsTakenByF(_kept, snapshot))) _kept = null;
        }

        /// <summary>The server has read this skill, stop, hold or recall. One it refuses leaves alone what waited before.</summary>
        private void Read(OwnOrder order, int readFrom, SnapshotMessage snapshot)
        {
            if (order.IsRefused) return;
            if (!(AbilitySlots.Of(order.Verb) is AbilitySlot slot))
            {
                // It is refused in the middle of a cast, for example, and one that runs already does not begin again.
                if (order.Verb != Verb.Recall || Told.RecallStartTick >= readFrom) _kept = null;
                return;
            }
            var kept = _spare;
            kept.Restart(order, readFrom, snapshot.Tick - 1);
            if (HasStarted(kept, slot, snapshot) || Waits(kept, snapshot)) (_kept, _spare) = (kept, kept == _first ? _second : _first);
        }

        /// <summary>He claims the Smith, so F has taken away what waited before it, as a stop order does (SmithStage.Halt). The snapshot already says that he stands still.</summary>
        private bool IsTakenByF(Kept kept, SnapshotMessage snapshot) =>
            _pressedF != null && _pressedF.Sequence > kept.Order.Sequence && _pressedF.Sequence <= snapshot.LastSequence && IsClaiming(snapshot.Smith);

        private bool IsClaiming(SmithSnapshot? smith)
        {
            for (int i = 0; smith != null && i < smith.Claims.Count; i++)
                if (smith.Claims[i].HeroId == _seat + 1) return true;
            return false;
        }

        private bool HasStarted(Kept kept, AbilitySlot slot, SnapshotMessage snapshot)
        {
            if (!(_rules.Heroes[_seat].Ability(slot) is AbilityDef ability)) return false;
            int started = snapshot.Own!.Abilities[(int)slot].NextCastTick - ability.TicksBetweenCasts;
            return started >= kept.ReadFrom && started < snapshot.Tick;
        }

        /// <summary>
        /// A cast can wait at the server for the end of another one or of a stun (<see cref="KeptCasts"/>). The snapshot does not say so, but it
        /// follows from the rest: the server has read it, it has not started, and what it waits for is not over.
        /// </summary>
        private bool Waits(Kept kept, SnapshotMessage snapshot)
        {
            var hero = _rules.Heroes[_seat];
            var slot = AbilitySlots.Of(kept.Order.Verb)!.Value;
            var own = snapshot.Own!;
            if (!(hero.Ability(slot) is AbilityDef ability) || snapshot.Own!.Abilities[(int)slot].IsLocked || HasStarted(kept, slot, snapshot)) return false;
            if (ability.Echo.HasValue && !snapshot.Own.Trail.HasValue) return false; // refused at the press
            var state = own.Abilities[(int)slot];
            int held = own.Cast is CastSnapshot cast ? KeptCasts.HeldUntil(hero, cast.Slot, cast.StartTick) : 0;
            int stunned = 0, disabled = 0;
            for (int i = 0; i < own.Statuses.Count; i++) // foreach over an interface makes a new object
            {
                var status = own.Statuses[i];
                if (status.Kind == StatusKind.Stun) stunned = Math.Max(stunned, status.EndTick);
                if (status.Kind == StatusKind.Stun || (status.Kind == StatusKind.Root && slot == AbilitySlot.E)) disabled = Math.Max(disabled, status.EndTick);
            }
            // Refused at the press, or later. The message about that can be later than the snapshot.
            var why = kept.Through is int through
                ? KeptCasts.WhyNoLonger(through, held, stunned, disabled)
                : KeptCasts.WhyNot(kept.ReadTo, held, disabled, state);
            if (why.HasValue) return false;
            kept.Through ??= disabled;
            // The second of two on one tick waits for the next one.
            return Math.Max(KeptCasts.FreeAt(held, disabled, state), kept.ReadTo + 1) >= snapshot.Tick;
        }

        private BagSnapshot _bag = BagSnapshot.Empty; // that he carries in the small world

        /// <summary>Makes the small world exactly what this snapshot says. Whoever is not in it is not in the way either.</summary>
        private void Load(SnapshotMessage snapshot)
        {
            _world.Tick = snapshot.Tick;
            _units.Load(snapshot.Match);
            // Whose they are does not matter here, and nothing but the next snapshot says that one is gone too early.
            _world.SetRamparts(snapshot.Ramparts.Count == 0 ? Array.Empty<Rampart>()
                : snapshot.Ramparts.Select(r => new Rampart(r.Team, EntityIds.None, 0, r.Place, Direction.From(r.Aim), r.LengthMm, r.WidthMm, r.RiseTick, r.EndTick)).ToArray());
            foreach (var hero in _world.Heroes)
            {
                Clear(hero);
                if (!(snapshot.Find(hero.EntityId) is HeroSnapshot seen)) continue;
                hero.RaiseTo(seen.Level);
                if (hero.Seat == _seat && snapshot.Match?.Bag is BagSnapshot bag && !bag.Equals(_bag))
                {
                    _bag = bag;
                    hero.Carry(new HeroBag(bag.Slots, bag.SpentGold)); // his numbers follow from it
                }
                hero.Hp = seen.Hp;
                hero.BrushRevealEndTick = int.MaxValue; // whoever is shown is seen, also in brush
                hero.Position = seen.Position;
                if (Direction.TryFrom(seen.Facing, out var facing)) hero.Facing = facing;
                if (hero.Seat == _seat && hero.IsAlive) LoadOwn(hero, seen, snapshot.Own!);
            }
            _before = Me.Position;

            foreach (var order in _orders) order.IsDone = false;
            _sequence = 0;
            _world.Seats[_seat].LastSequence = 0;
            _world.Seats[_seat].CommandLoad = 0;

            // The snapshot does not say which way round a wall it goes. If it was right about this moment, it goes on along its way.
            var way = _ways[snapshot.Tick % WaysKept];
            if (way.Tick == snapshot.Tick && Me.IsAlive) way.GiveTo(Me, _routes);
            way.Remember(snapshot.Tick, Me);
        }

        /// <summary>
        /// From a number in the snapshots to the one in the small world. <see cref="EntityIds.None"/> stays that, and <see cref="ShownUnits.Gone"/> is
        /// someone whom the newest snapshot does not show.
        /// </summary>
        private int IdOf(int shownId)
        {
            if (shownId == EntityIds.None) return shownId;
            if (!EntityIds.IsHero(shownId)) return _units.IdOf(shownId);
            return _newest!.Find(shownId) == null ? ShownUnits.Gone : shownId;
        }

        private int NameOf(int id) => EntityIds.IsHero(id) ? id : _units.NameOf(id);

        private static Vec2? PlaceOf(SnapshotMessage snapshot, int shownId) => snapshot.Find(shownId)?.Position ?? snapshot.Match?.Find(shownId)?.Position;

        /// <summary>
        /// Whoever walked until now is expected to walk on, and whoever dashes to finish it. Otherwise a chase would end here at every
        /// place where the other one was. It only matters for the own steps: nobody is drawn there.
        /// </summary>
        private void LetOthersGoOn(SnapshotMessage snapshot, SnapshotMessage? earlier)
        {
            foreach (var hero in _world.Heroes)
            {
                if (hero.Seat == _seat) continue;
                if (earlier == null || snapshot.Tick - earlier.Tick > MaxAheadTicks || !hero.IsAlive || !(snapshot.Find(hero.EntityId) is HeroSnapshot now)
                    || !(earlier.Find(hero.EntityId) is HeroSnapshot then) || then.Hp == 0 || now.Windup.HasValue)
                {
                    _dashes[hero.Seat] = null;
                    continue;
                }
                Vec2 way = now.Position - then.Position;
                _dashes[hero.Seat] = DashOf(hero, way, earlier.Tick, snapshot.Tick, _dashes[hero.Seat]) ?? SlideOf(hero, way, earlier.Tick, snapshot.Tick);
                if (_dashes[hero.Seat] is Dash dash && dash.EndTick > snapshot.Tick)
                {
                    // The rules move him, stop him at a wall and end it.
                    hero.Cast = new ActiveCast(0, dash.Slot, dash.StartTick, hero.Facing);
                    continue;
                }
                if (now.IsBlocking) hero.Cast = new ActiveCast(0, AbilitySlot.W, snapshot.Tick, hero.Facing); // slow steps
                long walked = way.Length * Simulation.TicksPerSecond / (snapshot.Tick - earlier.Tick);
                // Slower is a push or somebody who has just stopped. Nothing is known about how that goes on.
                if (walked < (long)hero.Def.SpeedMmPerSec * hero.CastWalkingBp / DamageFormula.FullBp / 2 || walked > FastestWalk(hero)) continue;
                if (HasStoppedAtSomeone(hero, way, earlier)) continue;
                Vec2 goal = hero.Position + Direction.From(way).Offset(hero.Def.SpeedMmPerSec);
                if (!Crossroads.Contains(goal)) continue;
                hero.Order = OrderKind.Move;
                hero.MoveGoal = goal;
            }
        }

        private static long FastestWalk(HeroState hero) => (long)hero.Def.SpeedMmPerSec * FastestWalkPercent / 100;

        /// <summary>
        /// Between two snapshots he came further along his facing than anyone walks, so he dashes. From how far it was follows when it began, and every
        /// player can read how long it takes.
        /// </summary>
        /// <param name="known">The dash that was seen before, also when it is over.</param>
        private static Dash? DashOf(HeroState hero, Vec2 way, int from, int to, Dash? known)
        {
            long length = way.Length;
            if (known is Dash last && last.EndTick >= from)
            {
                // Still the same one. Somebody or a wall may have stopped it.
                long expected = (long)last.StepMm * (Math.Min(to, last.EndTick) - from);
                return length * 2 < expected ? null : known;
            }
            if (length * Simulation.TicksPerSecond <= FastestWalk(hero) * (to - from)) return null;
            if (Vec2.Dot(way, hero.Facing.Offset(1_000)) <= 0) return null;
            for (int slot = 0; slot < AbilitySlots.Count; slot++)
            {
                if (!(hero.Def.Ability((AbilitySlot)slot)?.Dash is DashDef dash)) continue;
                int step = dash.DistanceMm / dash.Ticks;
                long ticks = Math.Min(Math.Min(dash.Ticks, to - from), (length + step / 2) / step);
                // Slower than a walk is no sign of a dash, and a push is not as far as one step of it.
                if (ticks < 1 || (long)step * Simulation.TicksPerSecond <= hero.Def.SpeedMmPerSec || length * 10 < step * 9L) continue;
                return new Dash((AbilitySlot)slot, to - (int)ticks - dash.FirstTick, to - (int)ticks + dash.Ticks, step);
            }
            return null;
        }

        /// <summary>
        /// A slide (ruling R70) is slower than a walk, so its length alone says nothing. But every step of it is the same, and straight along his
        /// facing. Without this he would be expected to walk on, and to push whoever stands in his way.
        /// </summary>
        private static Dash? SlideOf(HeroState hero, Vec2 way, int from, int to)
        {
            const int roundingMm = 2;
            for (int slot = 0; slot < AbilitySlots.Count; slot++)
            {
                if (!(hero.Def.Ability((AbilitySlot)slot)?.Dash is DashDef dash) || !dash.StopsAtBodies || to - from > dash.Ticks) continue;
                // It may have begun between the two, with fewer steps.
                for (int steps = to - from; steps > 0; steps--)
                {
                    Vec2 expected = hero.Facing.Offset((int)((long)dash.DistanceMm * steps / dash.Ticks));
                    if (Math.Abs(way.X - expected.X) > roundingMm || Math.Abs(way.Y - expected.Y) > roundingMm) continue;
                    return new Dash((AbilitySlot)slot, to - steps - dash.FirstTick, to - steps + dash.Ticks, dash.DistanceMm / dash.Ticks);
                }
            }
            return null;
        }

        /// <summary>
        /// He touches somebody in front of him who has not moved. Who walks on pushes, so this one does not: a slide that met a body looks like that
        /// (ruling R70), whatever part of its way it had made.
        /// </summary>
        private bool HasStoppedAtSomeone(HeroState hero, Vec2 way, SnapshotMessage earlier)
        {
            const int roundingMm = 2;
            foreach (var other in _world.Heroes)
            {
                if (other == hero || !other.IsAlive || !(earlier.Find(other.EntityId) is HeroSnapshot then) || then.Position != other.Position) continue;
                Vec2 to = other.Position - hero.Position;
                if (Vec2.Dot(to, way) > 0 && Ranges.InRange(hero.Position, other.Position, hero.Def.RadiusMm + other.Def.RadiusMm + roundingMm)) return true;
            }
            return false;
        }

        private void LoadOwn(HeroState hero, HeroSnapshot seen, OwnSnapshot own)
        {
            hero.MoveRemainder = own.MoveRemainder;
            hero.Order = own.Order;
            hero.OrderTargetId = IdOf(own.OrderTargetId);
            hero.MoveGoal = own.MoveGoal;
            if (own.Order == OrderKind.Attack && own.OrderTargetId == EntityIds.None || own.Order == OrderKind.Move && (own.MoveGoal == null || seen.Windup.HasValue))
            {
                // The target is out of sight. The hero goes to where it was seen last (SPEC section 04), also in steps during the
                // blow that has begun. Nobody else has a windup without an order to attack (ruling R64).
                hero.Order = OrderKind.Move;
                hero.LostTargetId = EntityIds.IsHero(_targetId) ? ShownUnits.Gone : ShownUnits.GoneUnit; // he steps only after a hero
                hero.TargetSeenAt = own.MoveGoal ?? _targetSeenAt ?? hero.Position;
                hero.MoveGoal = seen.Windup.HasValue ? (Vec2?)null : hero.TargetSeenAt;
            }
            if (seen.Windup is WindupSnapshot windup)
                hero.Windup = new AttackWindup(windup.CastId, windup.TargetId == EntityIds.None ? hero.LostTargetId : IdOf(windup.TargetId), windup.StartTick);
            hero.AttackReadyTick = own.AttackReadyTick;
            hero.RecallStartTick = seen.RecallStartTick;
            hero.Mark = own.Mark;
            hero.Trail = own.Trail;
            for (int slot = 0; slot < hero.Abilities.Length; slot++) hero.Abilities[slot] = own.Abilities[slot];
            if (own.Cast is CastSnapshot cast && Direction.TryFrom(cast.Aim, out var aim)) hero.Cast = new ActiveCast(cast.CastId, cast.Slot, cast.StartTick, aim, cast.DashStopped);
            var statuses = Of(_statuses, own.Statuses.Count);
            for (int i = 0; i < statuses.Length; i++) statuses[i] = new Status(own.Statuses[i].Kind, EntityIds.None, own.Statuses[i].AmountBp, own.Statuses[i].EndTick);
            hero.Statuses = statuses;
            if (_kept is Kept kept)
            {
                var slot = AbilitySlots.Of(kept.Order.Verb)!.Value;
                hero.BufferedCast = new BufferedCast(0, slot, kept.Order.Aim, kept.Through ?? 0);
            }
        }

        // Shields, guard and bonus are left out: they change only what a hit does.
        private static void Clear(HeroState hero)
        {
            hero.Hp = 0;
            hero.MoveRemainder = default;
            hero.Order = OrderKind.None;
            hero.OrderTargetId = EntityIds.None;
            hero.LostTargetId = EntityIds.None;
            hero.MoveGoal = null;
            hero.Windup = null;
            hero.AttackReadyTick = 0;
            hero.Cast = null;
            hero.RecallStartTick = null;
            hero.Mark = null;
            hero.Trail = null;
            hero.BufferedCast = null;
            hero.Statuses = Array.Empty<Status>();
            hero.Guard = null;
            hero.BrushRevealEndTick = 0;
            hero.NextSearchTick = 0;
            hero.Route = Array.Empty<Vec2>();
            hero.RouteGoal = null;
            hero.RoutePlace = default;
            hero.WayLeftMm = 0;
            hero.ProgressTick = 0;
        }

        /// <summary>One array for each length, to be written over.</summary>
        private static T[] Of<T>(T[][] kept, int length) => length > LongestKept ? new T[length] : kept[length];

        private static T[][] Lengths<T>() => Enumerable.Range(0, LongestKept + 1).Select(length => length == 0 ? Array.Empty<T>() : new T[length]).ToArray();

        /// <summary>One error on its way to nothing. Each has its own time, so a small one after it does not hold it up.</summary>
        private readonly struct Slide
        {
            private readonly Vec2 _error;
            private readonly int _ms;

            public Slide(Vec2 error, long nowMs, int ms)
            {
                _error = error;
                _ms = ms;
                EndMs = nowMs + ms;
            }

            public long EndMs { get; }

            public Vec2 LeftAt(long nowMs)
            {
                long left = Math.Max(0, EndMs - nowMs);
                return new Vec2((int)(_error.X * left / _ms), (int)(_error.Y * left / _ms));
            }
        }

        /// <summary>A dash of another hero, as far as the snapshots show it.</summary>
        private readonly struct Dash
        {
            public Dash(AbilitySlot slot, int startTick, int endTick, int stepMm)
            {
                Slot = slot;
                StartTick = startTick;
                EndTick = endTick;
                StepMm = stepMm;
            }

            public AbilitySlot Slot { get; }

            /// <summary>Of the cast.</summary>
            public int StartTick { get; }

            /// <summary>The first tick without a step.</summary>
            public int EndTick { get; }

            public int StepMm { get; }
        }

        /// <summary>A cast the server has read on one of these ticks and that may still wait.</summary>
        private sealed class Kept
        {
            public void Restart(OwnOrder order, int readFrom, int readTo)
            {
                Order = order;
                ReadFrom = readFrom;
                ReadTo = readTo;
                Through = null;
            }

            public OwnOrder Order { get; private set; } = null!; // by Restart
            public int ReadFrom { get; private set; }
            public int ReadTo { get; private set; }

            /// <summary>The end of the stun or root through which it waits, 0 without one. Null until it is known that it waits.</summary>
            public int? Through { get; set; }
        }

        /// <summary>
        /// What a hero remembers about its way around walls, as it was when a tick began. Its turns are a copy, because the rules write over theirs.
        /// </summary>
        private sealed class Way
        {
            private Vec2[] _turns = Array.Empty<Vec2>();
            private int _count, _nextSearchTick, _wayLeftMm, _progressTick;
            private Vec2? _goal;
            private Vec2 _place;

            public int Tick { get; private set; }

            public void Remember(int tick, HeroState hero)
            {
                Tick = tick;
                _count = hero.Route.Length;
                if (_turns.Length < _count) _turns = new Vec2[Math.Max(LongestKept, _count)];
                Array.Copy(hero.Route, _turns, _count);
                _goal = hero.RouteGoal;
                _place = hero.RoutePlace;
                _nextSearchTick = hero.NextSearchTick;
                _wayLeftMm = hero.WayLeftMm;
                _progressTick = hero.ProgressTick;
            }

            /// <summary>The rules check it themselves: a way to another goal, or from another place, is looked for again.</summary>
            public void GiveTo(HeroState hero, Vec2[][] routes)
            {
                hero.Route = Of(routes, _count);
                Array.Copy(_turns, hero.Route, _count);
                hero.RouteGoal = _goal;
                hero.RoutePlace = _place;
                hero.NextSearchTick = _nextSearchTick;
                hero.WayLeftMm = _wayLeftMm;
                hero.ProgressTick = _progressTick;
            }
        }
    }
}
