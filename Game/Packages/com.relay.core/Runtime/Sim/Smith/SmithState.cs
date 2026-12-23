using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The Smith during a match (SPEC section 10). The default value is right for tick 0. Nothing in it ever changes, so
    /// a plain copy is a save: every call gives back the next state.
    /// <para>Call in this order on every tick, none left out: <see cref="Strike"/> after movement and before shots fly,
    /// <see cref="Block"/> when a hero blocks his wave perfectly, <see cref="Claim"/> after all hits.
    /// Heroes always come lowest id first, the dead ones too.</para>
    /// </summary>
    public readonly struct SmithState
    {
        /// <summary>He never moves. This is the middle of the pit and of the map.</summary>
        public static readonly Vec2 Place = new Vec2(0, 0);

        public const int PitRadiusMm = 9_000;

        /// <summary>From his center to the center of the hero.</summary>
        public const int ClaimReachMm = 3_000;

        public const int Seals = 2;

        /// <summary>For a hero exactly on top of him. North favours neither side, because the map mirrors west and east.</summary>
        private static readonly Direction NoAim = Direction.From(new Vec2(0, 1));

        /// <summary>
        /// What a claim is worth, by visit (ruling R84). Nothing else knows these numbers, so change them here, together with the
        /// version of the rules.
        /// </summary>
        public static readonly IReadOnlyList<int> RamsByVisit = Array.AsReadOnly(new[] { 1, 2, 3, 4 });

        private readonly SmithClaim[]? _claims;

        private SmithState(bool isHere, int brokenSeals, Direction? aim, bool waveIsOpen, SmithReturn? pending,
            SmithClaim[]? claims, SmithRam? blueRam, SmithRam? redRam)
        {
            IsHere = isHere;
            BrokenSeals = brokenSeals;
            Aim = aim;
            WaveIsOpen = waveIsOpen;
            Return = pending;
            _claims = claims;
            BlueRam = blueRam;
            RedRam = redRam;
        }

        /// <summary>From his spawn until he is claimed or his time is up.</summary>
        public bool IsHere { get; }

        public int BrokenSeals { get; }

        /// <summary>Where the line points now, null when no windup runs. Everyone may see it.</summary>
        public Direction? Aim { get; }

        /// <summary>A wave has left and nobody has blocked it yet. It stays true when the wave hits or misses.</summary>
        public bool WaveIsOpen { get; }

        /// <summary>The return that is about to leave, null when there is none.</summary>
        public SmithReturn? Return { get; }

        /// <summary>The earliest start first, on one tick the lowest id first. Who starts first is done first. The order of the ids decides nothing between teams.</summary>
        public IReadOnlyList<SmithClaim> Claims => _claims ?? Array.Empty<SmithClaim>();

        /// <summary>What the last claim gave the blue team, null when it was red's. It stays here after its wave.</summary>
        public SmithRam? BlueRam { get; }

        /// <summary>The same for the red team.</summary>
        public SmithRam? RedRam { get; }

        /// <summary>Both seals are gone and he can be claimed.</summary>
        public bool IsKneeling => IsHere && BrokenSeals == Seals;

        /// <summary>How many rams the reward adds to the wave that spawns on this tick.</summary>
        public int ExtraRams(int tick, Team team, SmithLane lane) =>
            (team == Team.Blue ? BlueRam : RedRam) is SmithRam ram && ram.WaveTick == tick && ram.Lane == lane ? ram.Count : 0;

        /// <summary>His clock: the warning, coming, going, the return, and the windup up to the wave.</summary>
        /// <param name="heroes">With their places after this tick's movement.</param>
        public SmithTurn Strike(int tick, IReadOnlyList<SmithHero> heroes)
        {
            CheckHeroes(heroes);
            var events = new List<SmithEvent>();
            if (SmithClock.IsWarning(tick)) events.Add(new SmithEvent(SmithEventKind.Warned));

            if (SmithClock.IsSpawn(tick))
            {
                events.Add(new SmithEvent(SmithEventKind.Spawned));
                return new SmithTurn(new SmithState(true, 0, null, false, null, null, BlueRam, RedRam), events);
            }
            if (!IsHere || !(SmithClock.Age(tick) is int age)) return new SmithTurn(this, events);
            if (age >= SmithClock.StayTicks)
            {
                events.Add(new SmithEvent(SmithEventKind.Expired));
                return new SmithTurn(Gone(BlueRam, RedRam), events);
            }

            var pending = Return;
            if (pending is SmithReturn back && back.LeaveTick == tick)
            {
                events.Add(new SmithEvent(SmithEventKind.ReturnLeft, back.HeroId, place: back.Place, direction: back.Direction));
                pending = null;
            }

            var aim = Aim;
            bool waveIsOpen = WaveIsOpen;
            if (!IsKneeling && SmithClock.WindupAge(age) is int since)
            {
                const int LockAge = SmithClock.WindupTicks - SmithClock.LockTicks;
                if (since == 0)
                {
                    aim = AimAtNearest(heroes, NoAim);
                    events.Add(aim is Direction first
                        ? new SmithEvent(SmithEventKind.WindupStarted, direction: first)
                        : new SmithEvent(SmithEventKind.WindupSkipped));
                }
                else if (aim is Direction line)
                {
                    if (since < LockAge)
                    {
                        aim = AimAtNearest(heroes, line) ?? line;
                    }
                    else if (since == LockAge)
                    {
                        events.Add(new SmithEvent(SmithEventKind.AimLocked, direction: line));
                    }
                    else if (since == SmithClock.WindupTicks)
                    {
                        events.Add(new SmithEvent(SmithEventKind.WaveLeft, place: Place, direction: line));
                        aim = null;
                        waveIsOpen = true;
                    }
                }
            }
            return new SmithTurn(new SmithState(IsHere, BrokenSeals, aim, waveIsOpen, pending, _claims, BlueRam, RedRam), events);
        }

        /// <summary>
        /// A hero blocked his wave perfectly. Only the first block of a wave counts, any other call changes nothing.
        /// Do not call it for a return, or for a wave that hit.
        /// </summary>
        /// <param name="place">Where the hero stands.</param>
        /// <param name="aim">The way the hero aimed when the guard went up, not the way the hero faces.</param>
        public SmithTurn Block(int tick, int heroId, Vec2 place, Direction aim)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            if (heroId <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(heroId));
            if (aim == default) throw new ArgumentException("A return needs a direction.", nameof(aim));

            var events = new List<SmithEvent>();
            if (!IsHere || !WaveIsOpen) return new SmithTurn(this, events);

            int broken = BrokenSeals + 1;
            events.Add(new SmithEvent(SmithEventKind.SealBroken, heroId, place: place, direction: aim));
            if (broken == Seals) events.Add(new SmithEvent(SmithEventKind.Kneeled));
            var pending = new SmithReturn(heroId, place, aim, tick + SmithClock.ReturnTicks);
            return new SmithTurn(
                new SmithState(IsHere, broken, broken == Seals ? null : Aim, false, pending, _claims, BlueRam, RedRam), events);
        }

        /// <summary>
        /// Claims end, break, start and take pings, in this order. So a claim that is done on this tick
        /// cannot be broken on it any more.
        /// <para>Who starts first wins. When both teams are done on the same tick, both get the reward, so that neither the seat nor the side of the map
        /// decides. Of one team the lowest id counts, which makes no difference to anyone else.</para>
        /// </summary>
        /// <param name="heroes">As they are after this tick's hits.</param>
        /// <param name="blue">Only read on the tick on which a claim is done.</param>
        /// <param name="red">Only read on the tick on which a claim is done.</param>
        public SmithTurn Claim(int tick, IReadOnlyList<SmithHero> heroes, RoadsLeft blue, RoadsLeft red)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            CheckHeroes(heroes);
            var events = new List<SmithEvent>();
            if (!IsKneeling) return new SmithTurn(this, events);

            SmithRam? blueWon = null, redWon = null;
            foreach (var claim in Claims)
            {
                if (!claim.IsDone(tick)) continue;
                var team = Find(heroes, claim.HeroId).Team;
                if ((team == Team.Blue ? blueWon : redWon).HasValue) continue;
                var lane = claim.Ping ?? (team == Team.Blue ? blue : red).Shortest;
                var won = new SmithRam(lane, NextWave(tick), RamsByVisit[SmithClock.VisitAt(tick)]);
                if (team == Team.Blue) blueWon = won;
                else redWon = won;
                events.Add(new SmithEvent(SmithEventKind.Claimed, claim.HeroId, team, lane: lane));
            }
            if (events.Count > 0) return new SmithTurn(Gone(blueWon, redWon), events);

            var claims = new List<SmithClaim>();
            foreach (var claim in Claims)
            {
                var hero = Find(heroes, claim.HeroId);
                var reason = BreakOf(hero);
                if (reason == ClaimBreak.None) claims.Add(new SmithClaim(claim.HeroId, claim.StartTick, hero.Ping ?? claim.Ping));
                else events.Add(new SmithEvent(SmithEventKind.ClaimBroken, hero.Id, hero.Team, claimBreak: reason));
            }
            for (int i = 0; i < heroes.Count; i++)
            {
                var hero = heroes[i];
                if (!hero.PressesF || BreakOf(hero) != ClaimBreak.None || claims.Exists(c => c.HeroId == hero.Id)) continue;
                claims.Add(new SmithClaim(hero.Id, tick, hero.Ping));
                events.Add(new SmithEvent(SmithEventKind.ClaimStarted, hero.Id, hero.Team));
            }
            return new SmithTurn(
                new SmithState(IsHere, BrokenSeals, Aim, WaveIsOpen, Return, claims.ToArray(), BlueRam, RedRam), events);
        }

        /// <summary>Field order is fixed. An optional field is a bool, then the value if there is one.</summary>
        public void WriteTo(StateHasher hasher)
        {
            hasher.Add(IsHere);
            hasher.Add(BrokenSeals);
            hasher.Add(Aim.HasValue);
            if (Aim.HasValue)
            {
                hasher.Add(Aim.Value.X);
                hasher.Add(Aim.Value.Y);
            }
            hasher.Add(WaveIsOpen);
            hasher.Add(Return.HasValue);
            Return?.WriteTo(hasher);
            hasher.AddLength(Claims.Count);
            foreach (var claim in Claims) claim.WriteTo(hasher);
            hasher.Add(BlueRam.HasValue);
            BlueRam?.WriteTo(hasher);
            hasher.Add(RedRam.HasValue);
            RedRam?.WriteTo(hasher);
        }

        private static SmithState Gone(SmithRam? blueRam, SmithRam? redRam) => new SmithState(false, 0, null, false, null, null, blueRam, redRam);

        /// <summary>Null when nobody alive is in the pit. Equally far: the middle between them, because the lowest id would always be blue.</summary>
        /// <param name="onTop">The answer for a hero in the very same place.</param>
        private static Direction? AimAtNearest(IReadOnlyList<SmithHero> heroes, Direction onTop)
        {
            Vec2? nearest = null;
            long shortest = 0;
            for (int i = 0; i < heroes.Count; i++)
            {
                if (!heroes[i].IsAlive || !Ranges.InRange(Place, heroes[i].Place, PitRadiusMm)) continue;
                var offset = heroes[i].Place - Place;
                long length = offset.LengthSquared;
                if (nearest != null && length > shortest) continue;
                nearest = nearest != null && length == shortest ? nearest.Value + offset : offset;
                shortest = length;
            }
            if (nearest == null) return null;
            return Direction.TryFrom(nearest.Value, out var direction) ? direction : onTop;
        }

        private static ClaimBreak BreakOf(SmithHero hero)
        {
            if (hero.ClaimBreak != ClaimBreak.None) return hero.ClaimBreak;
            return Ranges.InRange(Place, hero.Place, ClaimReachMm) ? ClaimBreak.None : ClaimBreak.Moved;
        }

        /// <summary>Strictly later than the award (SPEC section 38). Waves go on for minutes after the last Smith (ruling R5).</summary>
        private static int NextWave(int awardTick)
        {
            int tick = awardTick + 1;
            while (WaveSchedule.At(tick) == null) tick++;
            return tick;
        }

        private static SmithHero Find(IReadOnlyList<SmithHero> heroes, int id)
        {
            for (int i = 0; i < heroes.Count; i++)
                if (heroes[i].Id == id) return heroes[i];
            throw new ArgumentException($"Hero {id} is claiming and missing from the list.", nameof(heroes));
        }

        private static void CheckHeroes(IReadOnlyList<SmithHero> heroes)
        {
            if (heroes == null) throw new ArgumentNullException(nameof(heroes));
            for (int i = 1; i < heroes.Count; i++)
                if (heroes[i].Id <= heroes[i - 1].Id) throw new ArgumentException("Heroes come lowest id first, each once.", nameof(heroes));
        }
    }
}
