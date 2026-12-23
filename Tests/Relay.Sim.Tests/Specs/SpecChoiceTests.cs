using Relay.Sim;
using static Relay.Sim.ChoiceSide;

namespace Relay.Sim.Tests.Specs
{
    /// <summary>The choices of T-043, used for specs. 2:00 is tick 3,600 and 2:15 is 4,050, 6:00 is 10,800 and 6:15 is 11,250.</summary>
    public class SpecChoiceTests
    {
        private static readonly ChoiceNode L = new(Left), R = new(Right), RL = new(Right, Left);

        private static ChoiceState Picked(params (int Tick, int Seat, ChoiceNode Node)[] picks)
        {
            var state = default(ChoiceState);
            foreach (var (tick, seat, node) in picks)
            {
                var turn = state.Pick(tick, seat, node);
                Assert.Equal(ChoiceRefusal.None, turn.Refusal);
                state = turn.Next;
            }
            return state;
        }

        [Fact]
        public void A_node_is_a_spec_and_an_upgrade()
        {
            string Of(HeroStats hero, ChoiceNode? node) => SpecChoice.Of(hero, node).ToString();
            Assert.Equal("None, None", Of(StatTable.Jinwoo, null));
            Assert.Equal("IronBody, None", Of(StatTable.Jinwoo, L));
            Assert.Equal("Vanguard, None", Of(StatTable.Braum, R));
            Assert.Equal("KillingBlow, Next", Of(StatTable.Jinwoo, new(Right, Right)));
            Assert.Equal("Hunter, TwinArrow", Of(StatTable.Kite, new(Left, Left)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Of(StatTable.Kite, new((ChoiceSide)3)));
        }

        /// <summary>Whoever picks early has nothing of it before the others. All of it begins on one tick, unless a cast is in the way.</summary>
        [Fact]
        public void Begins_for_all_on_the_deadline()
        {
            var state = Picked((3_600, 1, R), (4_049, 4, L));
            int[] began = new int[6];
            for (int tick = 3_600; tick < 11_300; tick++)
            {
                state = state.Advance(tick).Next;
                if (tick == 10_800) state = state.Pick(tick, 1, RL).Next;
                for (int seat = 0; seat < 6; seat++)
                {
                    var turn = SpecChoice.Apply(state, tick, seat, isCasting: seat == 5 && tick < 4_060);
                    state = turn.Next;
                    foreach (var e in turn.Events)
                    {
                        Assert.Equal((ChoiceEventKind.Applied, seat), (e.Kind, e.Seat));
                        if (e.Tier == ChoiceTier.Branch) began[seat] = tick;
                        else Assert.Equal(11_250, tick);
                    }
                }
                if (tick == 11_249) Assert.Equal(R, state.Of(1).Active);
            }
            Assert.Equal(new[] { 4_050, 4_050, 4_050, 4_050, 4_050, 4_060 }, began);
            Assert.Equal(RL, state.Of(1).Active);
            Assert.All(new[] { 0, 2, 3, 4, 5 }, seat => Assert.Equal(new ChoiceNode(Left, Left), state.Of(seat).Active));
        }

        [Fact]
        public void The_enemy_learns_it_with_everybody_else()
        {
            var state = Picked((3_700, 1, R), (10_900, 1, RL));
            ChoiceNode? For(Team viewer, int tick) => SpecChoice.KnownTo(viewer, state, tick, 1);
            // The own team knows all at once.
            Assert.Equal(RL, For(Team.Blue, 10_900));
            // The enemy: the spec from 2:15 on, the upgrade from 6:15 on.
            Assert.Equal(new ChoiceNode?[] { null, null, R, R, RL }, new[] { 3_700, 4_049, 4_050, 11_249, 11_250 }.Select(tick => For(Team.Red, tick)));
            Assert.Null(SpecChoice.KnownTo(Team.Red, state, 20_000, 0));
            // Red's own are as secret from blue.
            var red = Picked((3_700, 5, L));
            Assert.Equal((null, (ChoiceNode?)L), (SpecChoice.KnownTo(Team.Blue, red, 4_049, 5), SpecChoice.KnownTo(Team.Red, red, 3_700, 5)));
        }
    }
}
