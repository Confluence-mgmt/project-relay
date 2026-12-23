using Relay.Sim;
using Relay.Sim.Tests.Camps;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Heroes
{
    /// <summary>
    /// The first round of every hero on the real map, from the spawn to the third dead camp. How long it takes and what it costs, for someone who only
    /// stands there and for someone who plays well. A new hero belongs in <see cref="Heroes"/>.
    /// </summary>
    public class HeroRouteTests
    {
        private const int Jungler = 1;

        private static readonly (string Name, HeroDef Def)[] Heroes = { ("Jinwoo", JinwooKit.Hero), ("Braum", BraumKit.Hero), ("Kite", KiteKit.Hero), ("Mira", MiraKit.Hero) };

        private readonly ITestOutputHelper _output;

        public HeroRouteTests(ITestOutputHelper output) => _output = output;

        [Flags]
        public enum Play
        {
            Stands = 0,

            /// <summary>W whenever something is about to land and W is ready.</summary>
            Blocks = 1,

            /// <summary>Out of bites and slams. An archer keeps moving between his shots, in the ring.</summary>
            Moves = 2,
        }

        private readonly struct Round
        {
            public Round(int doneTick, int lost, int hpLeft, bool isAlive) => (DoneTick, Lost, HpLeft, IsAlive) = (doneTick, lost, hpLeft, isAlive);

            public int DoneTick { get; }
            public int Lost { get; }

            /// <summary>In percent of the maximum.</summary>
            public int HpLeft { get; }
            public bool IsAlive { get; }
        }

        [Fact]
        public void First_round_of_every_hero()
        {
            var rounds = new Dictionary<(string, Play), Round>();
            foreach (var (name, def) in Heroes)
                foreach (var play in new[] { Play.Stands, Play.Moves, Play.Blocks, Play.Blocks | Play.Moves })
                {
                    var round = PlayRound(name, def, play);
                    rounds[(name, play)] = round;
                    _output.WriteLine($"{name}, {play}: done at {round.DoneTick / 30.0:0.0} s with {round.HpLeft}% HP, lost {round.Lost}");
                }

            // Who is meant for the jungle takes as long as the other one, however he plays, within 10% (ruling R97).
            foreach (var play in rounds.Keys.Select(k => k.Item2).Distinct())
            {
                Round jinwoo = rounds[("Jinwoo", play)], braum = rounds[("Braum", play)];
                Assert.True(jinwoo.IsAlive && braum.IsAlive);
                Assert.InRange(braum.DoneTick, jinwoo.DoneTick * 0.9, jinwoo.DoneTick * 1.1);
            }
            // Standing still costs Jinwoo about half his HP, stepping aside less, and a player who also blocks is nearly full.
            Assert.InRange(rounds[("Jinwoo", Play.Stands)].HpLeft, 45, 65);
            Assert.InRange(rounds[("Jinwoo", Play.Moves)].HpLeft, 70, 90);
            Assert.InRange(rounds[("Jinwoo", Play.Blocks | Play.Moves)].HpLeft, 90, 100);
            Assert.True(rounds[("Jinwoo", Play.Blocks)].DoneTick < rounds[("Jinwoo", Play.Stands)].DoneTick - 120); // the break pays in time too

            // Everyone else finishes it alive when he moves. Kite must not stand there.
            foreach (var (name, _) in Heroes) Assert.True(rounds[(name, Play.Moves)].IsAlive && rounds[(name, Play.Moves)].HpLeft >= 50, name);
            Assert.False(rounds[("Kite", Play.Stands)].IsAlive);
        }

        private Round PlayRound(string name, HeroDef def, Play play)
        {
            var match = new CampMatch(def);
            match.Place(0, -68_000, 2_000).Place(Jungler, -68_000, 0).Place(2, -68_000, -2_000);
            var hero = match[Jungler];
            int dead = 0;
            var parts = new List<string>();
            foreach (int id in new[] { CampMatch.Fang, CampMatch.Shell, CampMatch.Ember })
            {
                Vec2 home = match.Of(id).State.Home;
                match.Walk(Jungler, home.X - 1_500, home.Y);
                int hpBefore = hero.Hp;
                while (match.Deaths.All(d => d.VictimId != id) && hero.Hp > 0)
                {
                    Assert.True(match.Tick < 6_000, $"{name}, {play}: camp {id} still has {match.Of(id).State.Hp} HP.");
                    if (match.Of(id).IsAlive) Fight(match, id, play);
                    match.Step();
                }
                if (hero.Hp == 0) return new Round(match.Tick, LostSoFar(), 0, false);
                dead = match.Tick - 1;
                int first = match.Events.First(e => e.TargetId == id && e.Kind == SimEventKind.Damage).Tick;
                parts.Add($"{(dead - first) / 30.0:0.0} s, {hpBefore} to {hero.Hp}");
            }
            _output.WriteLine($"    {string.Join("; ", parts)}");
            return new Round(dead, LostSoFar(), hero.Hp * 100 / hero.MaxHp, true);

            int LostSoFar() => match.Events.Where(e => e.TargetId == Jungler + 1 && e.Kind == SimEventKind.Damage).Sum(e => e.Amount);
        }

        private static void Fight(CampMatch match, int id, Play play)
        {
            var hero = match[Jungler];
            var camp = match.Of(id);
            var state = camp.State;
            Vec2 toCamp = camp.Place - hero.Position;
            bool isArcher = hero.Def.Basic.ProjectileSpeedMmPerSec > 0;
            CampTell? tell = state.Tell;

            // Who has his arms up hits back as soon as it is on its knees. Until then he waits for the hit.
            if (hero.IsBlocking)
            {
                if (state.Mode == CampMode.Kneeling) match.Attack(Jungler, id);
                return;
            }
            // Blocks what lands now. A bolt needs a few ticks more to arrive, and a guard is open for six at least.
            if (play.HasFlag(Play.Blocks) && tell is CampTell coming && coming.LandTick == match.Tick && IsReady(AbilitySlot.W) && hero.Cast == null && IsHit(coming))
            {
                match.Order(Jungler, Verb.CastW, x: toCamp.X, y: toCamp.Y);
                return;
            }
            if (hero.Windup.HasValue || hero.Cast.HasValue && hero.Cast.Value.Slot != AbilitySlot.Q) return;

            bool willBlock = play.HasFlag(Play.Blocks) && IsReady(AbilitySlot.W, by: tell?.LandTick ?? 0);
            if (play.HasFlag(Play.Moves) && !isArcher && tell is CampTell seen && state.Kind != CampKind.Ember && !willBlock && IsHit(seen))
            {
                // Just out of reach, and never out of the ring. As late as he can, so that a punch still fits in.
                int needed = CampNumbers.Of(state.Kind).LandMm + 60 - (int)(hero.Position - seen.Place).Length;
                int ticks = needed * 30 / hero.Def.SpeedMmPerSec + 2;
                if (seen.LandTick - match.Tick <= ticks || hero.AttackReadyTick > match.Tick + 1 && hero.Order != OrderKind.Move)
                {
                    Vec2 away = seen.Place + Direction.From(hero.Position - seen.Place).Offset(CampNumbers.Of(state.Kind).LandMm + 60);
                    if (state.IsInRing(away)) match.Walk(Jungler, away.X, away.Y);
                    return;
                }
            }
            if (play.HasFlag(Play.Moves) && !isArcher && hero.Order == OrderKind.Move && tell.HasValue && state.Kind != CampKind.Ember && !IsHit(tell.Value)) return; // waits outside

            if (IsReady(AbilitySlot.Q) && hero.Cast == null && toCamp.Length <= 2_800 + (isArcher ? 4_000 : 0) && state.IsInRing(hero.Position))
            {
                match.Order(Jungler, Verb.CastQ, x: toCamp.X, y: toCamp.Y);
                return;
            }
            if (isArcher && play.HasFlag(Play.Moves) && hero.AttackReadyTick > match.Tick + 1)
            {
                // Around its home near the edge of the ring, away from it.
                Vec2 out_ = hero.Position - state.Home;
                double angle = Math.Atan2(out_.Y, out_.X), camps = Math.Atan2(camp.Place.Y - state.Home.Y, camp.Place.X - state.Home.X);
                double turn = Math.Sin(angle - camps) >= 0 ? 0.5 : -0.5;
                match.Walk(Jungler, state.Home.X + (int)(3_800 * Math.Cos(angle + turn)), state.Home.Y + (int)(3_800 * Math.Sin(angle + turn)));
                return;
            }
            if (hero.OrderTargetId != id) match.Attack(Jungler, id);

            bool IsReady(AbilitySlot slot, int by = 0)
            {
                var ability = hero.Abilities[(int)slot];
                return ability.Charges > 0 || ability.NextChargeTick <= Math.Max(by, match.Tick);
            }
            bool IsHit(CampTell what) => state.Kind == CampKind.Ember || Ranges.InRange(what.Place, hero.Position, CampNumbers.Of(state.Kind).LandMm);
        }
    }
}
