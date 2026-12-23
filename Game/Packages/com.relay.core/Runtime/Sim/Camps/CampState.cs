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

        /// <summary>A hero blocked its attack. For a moment it does nothing and takes double damage.</summary>
        Kneeling = 4,
    }

    /// <summary>
    /// One camp during a match (SPEC section 09). Nothing in it can be changed from outside, so keeping the reference is a
    /// save: every call gives back the next state.
    /// <para>From tick 0 on, call <see cref="Act"/> once on every tick, after the heroes have moved and before shots fly.
    /// Then let the camp walk as the answer says. Then call <see cref="Hit"/> for each hit, in the order they land, and <see cref="Break"/>
    /// if a hero blocked it.</para>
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

        /// <summary>How many more ticks without a valid target it stays. <see cref="CampNumbers.PatienceTicks"/> unless it fights.</summary>
        public int Patience { get; private set; } = CampNumbers.PatienceTicks;

        /// <summary>The ticks in a row with a valid target, up to <see cref="CampNumbers.CalmDownTicks"/>.</summary>
        public int HeldTicks { get; private set; }

        /// <summary>The first tick on which it stands again. Null unless it kneels.</summary>
        public int? UpTick { get; private set; }

        /// <summary>The attack that is on its way. It stands still until it lands.</summary>
        public CampTell? Tell { get; private set; }

        /// <summary>The damage it still remembers, oldest first.</summary>
        public IReadOnlyList<CampDamage> Damage => _damage;

        public bool IsHere => Mode != CampMode.Away;

        /// <summary>Attacks and shots can hurt it.</summary>
        public bool CanBeHurt => Mode == CampMode.Calm || Mode == CampMode.Fighting || Mode == CampMode.Kneeling;

        /// <summary>What share of every hit it takes now, in basis points.</summary>
        public int TakenBp => Mode == CampMode.Kneeling ? CampNumbers.KneelingTakenBp : DamageFormula.FullBp;

        /// <summary>From here a hero can hurt and hold it. From anywhere else his hits do nothing.</summary>
        public bool IsInRing(Vec2 hero) => Ranges.InRange(Home, hero, CampNumbers.LeashMm);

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
        /// <param name="blue">What blue sees of it.</param>
        /// <param name="red">What red sees of it.</param>
        public CampTurn Act(int tick, Vec2 place, IReadOnlyList<CampHero> heroes, CampSight blue, CampSight red)
        {
            if (tick != NextTick) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {NextTick} comes next, not {tick}.");
            if (heroes == null) throw new ArgumentNullException(nameof(heroes));
            for (int i = 1; i < heroes.Count; i++)
                if (heroes[i].Id <= heroes[i - 1].Id) throw new ArgumentException("Heroes come lowest id first, each once.", nameof(heroes));

            var next = (CampState)MemberwiseClone();
            next.NextTick = tick + 1;
            var events = new List<CampEvent>();
            var walk = next.Play(tick, place, heroes, events);
            next._blueTimer = next.Look(_blueTimer, tick, blue);
            next._redTimer = next.Look(_redTimer, tick, red);
            return new CampTurn(next, events, walk);
        }

        /// <summary>
        /// A hero in the ring hit it, on the tick of the last <see cref="Act"/>. Leave out who is not (<see cref="IsInRing"/>). While it returns, and later on the tick of its death,
        /// this changes nothing.
        /// </summary>
        /// <param name="damage">After every multiplier, <see cref="TakenBp"/> too.</param>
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

        /// <summary>
        /// A perfect block stopped one of its attacks, on the tick of the last <see cref="Act"/> and after all hits of that tick, so that nobody's
        /// hit depends on who came first. It changes nothing unless the camp fights: one that kneels already gets up when it would have.
        /// </summary>
        public CampState Break(int tick)
        {
            if (tick < 0 || tick != NextTick - 1) throw new ArgumentOutOfRangeException(nameof(tick), $"Blocks belong to tick {NextTick - 1}, not {tick}.");
            if (Mode != CampMode.Fighting) return this;
            var next = (CampState)MemberwiseClone();
            next.Mode = CampMode.Kneeling;
            next.Tell = null;
            next.UpTick = tick + 1 + CampNumbers.KneelTicks;
            next.ReadyTick = Math.Max(ReadyTick, next.UpTick.Value + CampNumbers.RecoverTicks);
            return next;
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
            hasher.Add(Patience);
            hasher.Add(HeldTicks);
            WriteTo(hasher, UpTick);
            hasher.Add(Tell.HasValue);
            Tell?.WriteTo(hasher);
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

            if (Mode == CampMode.Kneeling)
            {
                // Its patience stands still. What it remembers of its attackers does not.
                Forget(tick);
                if (tick < UpTick) return null;
                Mode = CampMode.Fighting;
                UpTick = null;
            }

            CampHero? target = null;
            if (Mode == CampMode.Fighting)
            {
                Forget(tick);
                target = PickTarget(place, heroes);
                TargetId = target?.Id ?? EntityIds.None;
                Wait(target.HasValue);
            }
            if (Mode != CampMode.Returning && (Patience == 0 || !IsInRing(place)))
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

            if (Tell is CampTell tell && tell.LandTick == tick) Land(tell, place, numbers, heroes, events);
            if (Tell.HasValue || !(target is CampHero prey)) return null;
            if (!Ranges.InRange(place, prey.Place, numbers.ReachMm)) return new CampWalk(prey.Place, CampNumbers.ChaseMmPerSec);
            if (tick >= ReadyTick) Attack(tick, place, prey, numbers, events);
            return null;
        }

        private void Attack(int tick, Vec2 place, CampHero prey, CampNumbers numbers, List<CampEvent> events)
        {
            ReadyTick = tick + numbers.PeriodTicks;
            int heroId = Kind == CampKind.Shell ? EntityIds.None : prey.Id;
            Tell = new CampTell(heroId, place, tick + numbers.TellTicks);
            var started = Kind == CampKind.Fang ? CampEventKind.BiteStarted : Kind == CampKind.Shell ? CampEventKind.SlamStarted : CampEventKind.BoltStarted;
            events.Add(new CampEvent(started, heroId, place: place));
        }

        /// <summary>A bite and a bolt are for the hero of the tell, wherever he is by now and whoever else has hurt it since.</summary>
        private void Land(CampTell tell, Vec2 place, CampNumbers numbers, IReadOnlyList<CampHero> heroes, List<CampEvent> events)
        {
            Tell = null;
            if (Kind == CampKind.Shell)
            {
                events.Add(new CampEvent(CampEventKind.SlamLanded, place: tell.Place));
                for (int i = 0; i < heroes.Count; i++)
                {
                    if (heroes[i].IsAlive && Ranges.InRange(tell.Place, heroes[i].Place, numbers.LandMm))
                        events.Add(new CampEvent(CampEventKind.SlamHit, heroes[i].Id, numbers.Damage, tell.Place));
                }
                return;
            }

            for (int i = 0; i < heroes.Count; i++)
            {
                var prey = heroes[i];
                if (prey.Id != tell.HeroId || !prey.IsAlive) continue;
                if (Kind == CampKind.Ember)
                {
                    var aim = Direction.TryFrom(prey.Place - place, out var direction) ? direction : NoAim;
                    events.Add(new CampEvent(CampEventKind.BoltLeft, prey.Id, numbers.Damage, place, aim));
                }
                else if (Ranges.InRange(place, prey.Place, numbers.LandMm)) events.Add(new CampEvent(CampEventKind.Bite, prey.Id, numbers.Damage));
                else events.Add(new CampEvent(CampEventKind.BiteMissed, prey.Id));
                return;
            }
            events.Add(new CampEvent(CampEventKind.TellStopped, tell.HeroId));
        }

        private void Wait(bool hasTarget)
        {
            if (!hasTarget)
            {
                HeldTicks = 0;
                Patience--;
                return;
            }
            if (HeldTicks < CampNumbers.CalmDownTicks) HeldTicks++;
            if (HeldTicks == CampNumbers.CalmDownTicks) Patience = CampNumbers.PatienceTicks;
        }

        /// <summary>Another mode, with nothing left of the fight.</summary>
        private void Settle(CampMode mode, int hp)
        {
            Mode = mode;
            Hp = hp;
            TargetId = EntityIds.None;
            ReadyTick = 0;
            Patience = CampNumbers.PatienceTicks;
            HeldTicks = 0;
            UpTick = null;
            Tell = null;
            _damage = Array.Empty<CampDamage>();
        }

        /// <summary>
        /// What a team knows after this tick's look. Whoever finds the home empty learns only that: a camp that fights somewhere out of sight
        /// has to look the same as a dead one, or the map would tell of a fight that nobody has seen.
        /// </summary>
        private CampTimer Look(CampTimer known, int tick, CampSight sight)
        {
            if (tick >= MatchClock.OvertimeTick) return new CampTimer(CampTimerKind.Over);
            if (known.Kind == CampTimerKind.Returns && tick >= known.ReturnTick) known = new CampTimer(CampTimerKind.Standing);
            if (IsHere && sight.SeesCamp) return new CampTimer(CampTimerKind.Standing);
            return sight.SeesHome && known.Kind == CampTimerKind.Standing ? new CampTimer(CampTimerKind.Unknown) : known;
        }

        /// <summary>
        /// The most damage in memory, then the nearest. If that is equal too, it keeps the one it has, and without one it takes the intruder: the hero
        /// of the team whose half it does not stand on. So its owner has the small advantage and no color does. Last comes the lowest seat.
        /// Only living heroes inside the ring who have done damage count.
        /// </summary>
        private CampHero? PickTarget(Vec2 place, IReadOnlyList<CampHero> heroes)
        {
            foreach (var damage in _damage)
                if (!Contains(heroes, damage.HeroId)) throw new ArgumentException($"Hero {damage.HeroId} hit the camp and is missing from the list.", nameof(heroes));

            CampHero? best = null;
            long bestDamage = 0, bestDistance = 0;
            int bestRight = 0;
            for (int i = 0; i < heroes.Count; i++)
            {
                var hero = heroes[i];
                if (!hero.IsAlive || !IsInRing(hero.Place)) continue;
                long done = 0;
                foreach (var damage in _damage)
                    if (damage.HeroId == hero.Id) done += damage.Damage;
                long distance = (hero.Place - place).LengthSquared;
                int right = hero.Id == TargetId ? 2 : IsIntruder(hero.Id) ? 1 : 0;
                if (done == 0) continue;
                if (best.HasValue && (done, -distance, right).CompareTo((bestDamage, -bestDistance, bestRight)) <= 0) continue;
                best = hero;
                bestDamage = done;
                bestDistance = distance;
                bestRight = right;
            }
            return best;
        }

        private bool IsIntruder(int heroId) => Crossroads.TeamOf(heroId - EntityIds.FirstHero) == Team.Blue != Home.X < 0;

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
