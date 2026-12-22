using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>What a camp is doing.</summary>
    public enum CampMode
    {
        /// <summary>Not on the map: before its first spawn, dead, or after 15:00.</summary>
        Away = 0,

        /// <summary>At home. It attacks nobody first.</summary>
        Calm = 1,

        Fighting = 2,

        /// <summary>On its way home. Nothing hurts it.</summary>
        Returning = 3,
    }

    /// <summary>
    /// One camp during a match (SPEC section 09). Nothing in it can be changed from outside, so keeping the reference is a
    /// save: every call gives back the next state.
    /// <para>From tick 0 on, call <see cref="Act"/> once on every tick, after the heroes have moved and before shots fly.
    /// Then let the camp walk as the answer says. Then call <see cref="Hit"/> for each hit, in the order they land.</para>
    /// </summary>
    public sealed class CampState
    {
        /// <summary>For a hero exactly on top of it. North favours neither side, because the map mirrors west and east.</summary>
        private static readonly Direction NoAim = Direction.From(new Vec2(0, 1));

        private CampDamage[] _damage = Array.Empty<CampDamage>();
        private CampTimer _blueTimer, _redTimer;
        private int? _deathTick;

        /// <summary>A camp on tick 0.</summary>
        public CampState(CampKind kind, Vec2 home)
        {
            CampNumbers.Of(kind); // refuses a kind that does not exist
            Kind = kind;
            Home = home;
            SpawnTick = CampNumbers.FirstSpawnTick;
            // Everyone knows the first spawn. It is a rule of the game, not something to scout.
            _blueTimer = _redTimer = new CampTimer(CampTimerKind.Returns, CampNumbers.FirstSpawnTick);
        }

        public CampKind Kind { get; }
        public Vec2 Home { get; }
        public int Id; int _prey, _spent, _inside;

        /// <summary>The tick <see cref="Act"/> expects next. Hits belong to the one before.</summary>
        public int NextTick { get; private set; }

        public CampMode Mode { get; private set; }

        /// <summary>Zero while it is away.</summary>
        public int Hp { get; private set; }

        /// <summary>When it comes. Only the server may know this one: teams get <see cref="TimerFor"/>. Null while it is here, and once it never comes back.</summary>
        public int? SpawnTick { get; private set; }

        /// <summary>Who it follows, <see cref="EntityIds.None"/> for nobody.</summary>
        public int TargetId { get; private set; }

        /// <summary>The earliest start of its next attack. Zero unless it fights.</summary>
        public int ReadyTick { get; private set; }

        /// <summary>The first tick in a row without a valid target, null while it has one.</summary>
        public int? LostTick { get; private set; }

        public CampSlam? Slam { get; private set; }

        /// <summary>The damage it still remembers, oldest first.</summary>
        public IReadOnlyList<CampDamage> Damage => _damage;

        public bool IsHere => Mode != CampMode.Away;

        /// <summary>Attacks and shots can hurt it.</summary>
        public bool CanBeHurt => Mode == CampMode.Calm || Mode == CampMode.Fighting;

        /// <summary>What this team may be told. It never gives away a death the team has not seen.</summary>
        public CampTimer TimerFor(Team team)
        {
            switch (team)
            {
                case Team.Blue: return _blueTimer;
                case Team.Red: return _redTimer;
                default: throw new ArgumentOutOfRangeException(nameof(team));
            }
        }

        /// <summary>
        /// Coming and going, the target, the attack and the walk of one tick. On the tick it spawns, put it at its home.
        /// </summary>
        /// <param name="place">Where it stands now. Not read while it is away.</param>
        /// <param name="heroes">With their places after this tick's movement. Lowest id first, the dead ones too.</param>
        /// <param name="blueSees">Blue sees the camp, or its home while it is away.</param>
        /// <param name="redSees">Red sees the camp, or its home while it is away.</param>
        public CampTurn Act(int tick, Vec2 place, IReadOnlyList<CampHero> heroes, bool blueSees, bool redSees)
        {
            if (tick != NextTick) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {NextTick} comes next, not {tick}.");
            if (heroes == null) throw new ArgumentNullException(nameof(heroes));
            for (int i = 1; i < heroes.Count; i++)
                if (heroes[i].Id <= heroes[i - 1].Id) throw new ArgumentException("Heroes come lowest id first, each once.", nameof(heroes));

            var next = (CampState)MemberwiseClone();
            next.NextTick = tick + 1;
            var events = new List<CampEvent>();
            var walk = next.Play(tick, place, heroes, events);
            next._blueTimer = next.Look(_blueTimer, tick, blueSees);
            next._redTimer = next.Look(_redTimer, tick, redSees);
            return new CampTurn(next, events, walk);
        }

        /// <summary>
        /// A hero hit it, on the tick of the last <see cref="Act"/>. While it returns, and later on the tick of its death,
        /// this changes nothing.
        /// </summary>
        /// <param name="damage">After every multiplier.</param>
        /// <param name="blueSees">Blue sees the camp, so blue would see it die.</param>
        /// <param name="redSees">Red sees the camp, so red would see it die.</param>
        public CampTurn Hit(int tick, int heroId, int damage, bool blueSees, bool redSees)
        {
            if (tick < 0 || tick != NextTick - 1) throw new ArgumentOutOfRangeException(nameof(tick), $"Hits belong to tick {NextTick - 1}, not {tick}.");
            if (heroId <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(heroId));
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));

            var events = new List<CampEvent>();
            if (Mode == CampMode.Returning || _deathTick == tick) return new CampTurn(this, events);
            if (Mode == CampMode.Away) throw new InvalidOperationException("The camp is not here.");

            var next = (CampState)MemberwiseClone();
            if (damage >= Hp)
            {
                events.Add(new CampEvent(CampEventKind.Died, heroId));
                next.Settle(CampMode.Away, 0);
                next._deathTick = tick;
                int back = tick + CampNumbers.RespawnTicks;
                next.SpawnTick = back < MatchClock.OvertimeTick ? back : (int?)null;
                var timer = next.SpawnTick.HasValue ? new CampTimer(CampTimerKind.Returns, back) : new CampTimer(CampTimerKind.Over);
                if (blueSees) next._blueTimer = timer;
                if (redSees) next._redTimer = timer;
                return new CampTurn(next, events);
            }

            next.Hp = Hp - damage;
            next.Remember(heroId, tick, damage);
            if (Mode == CampMode.Calm)
            {
                next.Mode = CampMode.Fighting;
                next.ReadyTick = tick + CampNumbers.Of(Kind).PeriodTicks;
                events.Add(new CampEvent(CampEventKind.Woke, heroId));
            }
            return new CampTurn(next, events);
        }

        /// <summary>Field order is fixed. An optional field is a bool, then the value if there is one.</summary>
        public void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Kind);
            hasher.Add(Home.X);
            hasher.Add(Home.Y);
            hasher.Add(NextTick);
            hasher.Add((int)Mode);
            hasher.Add(Hp);
            WriteTo(hasher, SpawnTick);
            WriteTo(hasher, _deathTick);
            hasher.Add(TargetId);
            hasher.Add(ReadyTick);
            WriteTo(hasher, LostTick);
            hasher.Add(Slam.HasValue);
            Slam?.WriteTo(hasher);
            hasher.AddLength(_damage.Length);
            foreach (var damage in _damage) damage.WriteTo(hasher);
            _blueTimer.WriteTo(hasher);
            _redTimer.WriteTo(hasher);
        }

        private static void WriteTo(StateHasher hasher, int? value)
        {
            hasher.Add(value.HasValue);
            if (value.HasValue) hasher.Add(value.Value);
        }

        // The methods below change this object. Only a fresh copy may call them, before anyone else has it.

        private CampWalk? Play(int tick, Vec2 place, IReadOnlyList<CampHero> heroes, List<CampEvent> events)
        {
            if (tick >= MatchClock.OvertimeTick)
            {
                if (IsHere) events.Add(new CampEvent(CampEventKind.Removed));
                Settle(CampMode.Away, 0);
                SpawnTick = null;
                return null;
            }

            var numbers = CampNumbers.Of(Kind);
            if (Mode == CampMode.Away)
            {
                if (SpawnTick != tick) return null;
                SpawnTick = null;
                Settle(CampMode.Calm, numbers.MaxHp);
                events.Add(new CampEvent(CampEventKind.Spawned));
                return null;
            }

            CampHero? target = null;
            if (Mode == CampMode.Fighting)
            {
                Forget(tick);
                target = PickTarget(place, heroes);
                TargetId = target?.Id ?? EntityIds.None;
                LostTick = target.HasValue ? null : LostTick ?? tick;
                if (target.HasValue) { if (++_inside >= 60) _spent = 0; } else { _spent++; _inside = 0; }
            }
            if (Mode != CampMode.Returning
                && ((Tune.NewLeash ? _spent >= Tune.Patience : tick - LostTick >= CampNumbers.PatienceTicks) || !Ranges.InRange(Home, place, CampNumbers.LeashMm)))
            {
                Settle(CampMode.Returning, Hp);
                events.Add(new CampEvent(CampEventKind.GaveUp));
            }

            if (Mode == CampMode.Returning)
            {
                if (place != Home) return new CampWalk(Home, CampNumbers.ReturnMmPerSec);
                Settle(CampMode.Calm, numbers.MaxHp);
                events.Add(new CampEvent(CampEventKind.GotHome));
            }
            if (Mode == CampMode.Calm)
                return place == Home ? (CampWalk?)null : new CampWalk(Home, CampNumbers.ChaseMmPerSec);

            if (Id>0 && tick < Tune.StagEnd[Id]) Slam = null;
            if (Slam is CampSlam slam && slam.LandTick == tick) Land(tick, place, slam, numbers, heroes, events);
            if (Slam.HasValue || !(target is CampHero prey)) return null;
            if (Id>0 && tick < Tune.StagEnd[Id]) { ReadyTick=Math.Max(ReadyTick,Tune.StagEnd[Id]+15); return null; }
            if (!Ranges.InRange(place, prey.Place, Kind == CampKind.Fang && Tune.Tells ? Tune.FangStart : numbers.ReachMm)) return new CampWalk(prey.Place, CampNumbers.ChaseMmPerSec);
            if (tick >= ReadyTick) Attack(tick, place, prey, numbers, events);
            return null;
        }

        private void Attack(int tick, Vec2 place, CampHero prey, CampNumbers numbers, List<CampEvent> events)
        {
            ReadyTick = tick + numbers.PeriodTicks;
            if (Tune.Tells && Kind != CampKind.Shell) { _prey = prey.Id; Slam = new CampSlam(place, tick + 15); return; }
            switch (Kind)
            {
                case CampKind.Fang:
                    events.Add(new CampEvent(CampEventKind.Bite, prey.Id, numbers.Damage));
                    break;
                case CampKind.Shell:
                    Slam = new CampSlam(place, tick + numbers.TellTicks);
                    events.Add(new CampEvent(CampEventKind.SlamStarted, place: place));
                    break;
                case CampKind.Ember:
                    var aim = Direction.TryFrom(prey.Place - place, out var direction) ? direction : NoAim;
                    events.Add(new CampEvent(CampEventKind.BoltLeft, prey.Id, numbers.Damage, place, aim));
                    break;
                default:
                    throw new InvalidOperationException($"No attack for {Kind}.");
            }
        }

        private void Land(int tick, Vec2 place, CampSlam slam, CampNumbers numbers, IReadOnlyList<CampHero> heroes, List<CampEvent> events)
        {
            Slam = null;
            if (Kind != CampKind.Shell) {
                for (int i = 0; i < heroes.Count; i++) { var h = heroes[i]; 
                    if (Kind == CampKind.Fang && h.Id == _prey && h.IsAlive && Ranges.InRange(place, h.Place, 2_800)) events.Add(new CampEvent(CampEventKind.Bite, h.Id, numbers.Damage));
                    if (Kind == CampKind.Ember && h.Id == TargetId) events.Add(new CampEvent(CampEventKind.BoltLeft, h.Id, numbers.Damage, place, Direction.TryFrom(h.Place - place, out var d) ? d : NoAim)); }
                return; }
            events.Add(new CampEvent(CampEventKind.SlamLanded, place: slam.Place));
            for (int i = 0; i < heroes.Count; i++)
            {
                if (heroes[i].IsAlive && Ranges.InRange(slam.Place, heroes[i].Place, numbers.ReachMm))
                    events.Add(new CampEvent(CampEventKind.SlamHit, heroes[i].Id, numbers.Damage, slam.Place));
            }
        }

        /// <summary>Another mode, with nothing left of the fight.</summary>
        private void Settle(CampMode mode, int hp)
        {
            Mode = mode;
            Hp = hp;
            TargetId = EntityIds.None;
            ReadyTick = 0;
            LostTick = null;
            Slam = null;
            _damage = Array.Empty<CampDamage>(); _spent = _inside = 0;
        }

        /// <summary>What a team knows after this tick's look.</summary>
        private CampTimer Look(CampTimer known, int tick, bool sees)
        {
            if (tick >= MatchClock.OvertimeTick) return new CampTimer(CampTimerKind.Over);
            if (known.Kind == CampTimerKind.Returns && tick >= known.ReturnTick) known = new CampTimer(CampTimerKind.Standing);
            if (!sees) return known;
            if (IsHere) return new CampTimer(CampTimerKind.Standing);
            return known.Kind == CampTimerKind.Standing ? new CampTimer(CampTimerKind.Unknown) : known;
        }

        /// <summary>
        /// The most damage in memory, then the nearest, then the lowest id. Only living heroes inside the leash who have
        /// done damage count.
        /// </summary>
        private CampHero? PickTarget(Vec2 place, IReadOnlyList<CampHero> heroes)
        {
            foreach (var damage in _damage)
                if (!Contains(heroes, damage.HeroId)) throw new ArgumentException($"Hero {damage.HeroId} hit the camp and is missing from the list.", nameof(heroes));

            CampHero? best = null;
            long bestDamage = 0, bestDistance = 0;
            for (int i = 0; i < heroes.Count; i++)
            {
                var hero = heroes[i];
                if (!hero.IsAlive || !Ranges.InRange(Home, hero.Place, CampNumbers.LeashMm)) continue;
                long done = 0;
                foreach (var damage in _damage)
                    if (damage.HeroId == hero.Id) done += damage.Damage;
                long distance = (hero.Place - place).LengthSquared;
                if (done == 0 || done < bestDamage || done == bestDamage && distance >= bestDistance) continue;
                best = hero;
                bestDamage = done;
                bestDistance = distance;
            }
            return best;
        }

        private static bool Contains(IReadOnlyList<CampHero> heroes, int id)
        {
            for (int i = 0; i < heroes.Count; i++)
                if (heroes[i].Id == id) return true;
            return false;
        }

        private void Forget(int tick)
        {
            int old = 0;
            while (old < _damage.Length && tick - _damage[old].Tick >= CampNumbers.DamageMemoryTicks) old++;
            if (old > 0) _damage = _damage[old..];
        }

        private void Remember(int heroId, int tick, int damage)
        {
            var more = new CampDamage[_damage.Length + 1];
            _damage.CopyTo(more, 0);
            more[_damage.Length] = new CampDamage(heroId, tick, damage);
            _damage = more;
        }
    }
}
