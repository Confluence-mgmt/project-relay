using Relay.Sim;
using static Relay.Sim.ChoiceEventKind;
using static Relay.Sim.ChoiceSide;

namespace Relay.Sim.Tests.Choices
{
    // Ticks are written out: 30 per second. The branch is open from 02:00 = 3600 and ends at 02:15 = 4050,
    // the upgrade is open from 06:00 = 10800 and ends at 06:15 = 11250.
    public class ChoiceTests
    {
        private static readonly ChoiceNode L = new(Left), R = new(Right);
        private static readonly ChoiceNode LL = new(Left, Left), LR = new(Left, Right), RL = new(Right, Left), RR = new(Right, Right);

        [Fact]
        public void Opens_on_time()
        {
            // The rules never ask whether a hero lives, so a dead one gets the same offer. Seat 2 is in a cast all the time.
            var run = new ChoiceRun();
            run.Casting.Add(2);
            var offers = new List<(int From, int To, ChoiceTier Tier)>[ChoiceState.SeatCount];
            for (int seat = 0; seat < offers.Length; seat++) offers[seat] = new();
            while (run.Tick < 27_000)
            {
                int tick = run.Tick;
                run.Step();
                for (int seat = 0; seat < offers.Length; seat++)
                {
                    if (run.State.Offer(tick, seat) is not ChoiceTier tier) continue;
                    var mine = offers[seat];
                    if (mine.Count > 0 && mine[^1].To == tick - 1 && mine[^1].Tier == tier) mine[^1] = (mine[^1].From, tick, tier);
                    else mine.Add((tick, tick, tier));
                }
            }
            foreach (var mine in offers)
                Assert.Equal(new[] { (3600, 4049, ChoiceTier.Branch), (10800, 11249, ChoiceTier.Upgrade) }, mine);

            // The window itself ends the offer, also before the clock has run on the tick of the deadline.
            Assert.Equal(new ChoiceTier?[] { null, ChoiceTier.Branch, ChoiceTier.Branch, null, null, ChoiceTier.Upgrade, ChoiceTier.Upgrade, null },
                new[] { 3599, 3600, 4049, 4050, 10_799, 10_800, 11_249, 11_250 }.Select(tick => default(ChoiceState).Offer(tick, 0)));

            // One message for all, in the tick on which picks are first taken.
            Assert.Equal(new[] { (3600, ChoiceTier.Branch), (10800, ChoiceTier.Upgrade) },
                run.Log.Where(x => x.Event.Kind == Opened).Select(x => (x.Tick, x.Event.Tier)));
            Assert.All(run.Of(Opened), x => Assert.Equal((ChoiceState.NoSeat, (ChoiceNode?)null), (x.Seat, x.Node)));

            // The first and the last tick of each window take a pick, one tick outside they do not.
            foreach (var (tick, node, answer) in new[]
            {
                (0, R, ChoiceRefusal.TooEarly), (3599, R, ChoiceRefusal.TooEarly), (3600, R, ChoiceRefusal.None),
                (4049, R, ChoiceRefusal.None), (4050, R, ChoiceRefusal.TooLate), (20_000, R, ChoiceRefusal.TooLate),
                (3600, LR, ChoiceRefusal.TooEarly), (10799, LR, ChoiceRefusal.TooEarly), (10800, LR, ChoiceRefusal.None),
                (11249, LR, ChoiceRefusal.None), (11250, LR, ChoiceRefusal.TooLate), (20_000, LR, ChoiceRefusal.TooLate),
            })
                Assert.Equal((tick, node, answer), (tick, node, new ChoiceRun().Until(tick).Step((1, node)).Single()));

            // The offer is gone for the one who has picked, and only for that one.
            var one = new ChoiceRun().Until(3700);
            one.Step((4, R));
            Assert.Equal(new ChoiceTier?[] { ChoiceTier.Branch, ChoiceTier.Branch, ChoiceTier.Branch, ChoiceTier.Branch, null, ChoiceTier.Branch },
                Enumerable.Range(0, 6).Select(seat => one.State.Offer(3700, seat)));
            one.Until(10_801);
            Assert.Equal(ChoiceTier.Upgrade, one.State.Offer(10_800, 4));
            one.Step((4, RL));
            Assert.Null(one.State.Offer(10_801, 4));
            Assert.Equal(ChoiceTier.Upgrade, one.State.Offer(10_801, 3));
        }

        [Fact]
        public void First_pick_is_final()
        {
            var run = new ChoiceRun().Until(3650);

            // Two in one tick: the first in the list wins.
            Assert.Equal(new[] { ChoiceRefusal.None, ChoiceRefusal.AlreadyPicked }, run.Step((3, R), (3, L)));
            Assert.Equal((R, R), (run.State.Of(3).Picked, run.State.Of(3).Active));
            Assert.Equal(new[] { (3650, 3, (ChoiceNode?)R) }, run.Of(Picked));

            // Nothing that is refused changes anything or makes an event.
            Refused(run, 3, R, ChoiceRefusal.AlreadyPicked);
            Refused(run, 3, L, ChoiceRefusal.AlreadyPicked);
            Refused(run, 3, RL, ChoiceRefusal.TooEarly);
            Refused(run, 0, LL, ChoiceRefusal.TooEarly);
            foreach (var unknown in new[]
            {
                default, new ChoiceNode((ChoiceSide)3), new ChoiceNode((ChoiceSide)(-1)), new ChoiceNode(Left, 0),
                new ChoiceNode(Right, (ChoiceSide)3), new ChoiceNode(0, Left), new ChoiceNode((ChoiceSide)3, Right),
            })
            {
                Assert.False(unknown.IsKnown);
                Refused(run, 0, unknown, ChoiceRefusal.UnknownNode);
                Refused(run, 3, unknown, ChoiceRefusal.UnknownNode);
            }
            Assert.All(new[] { L, R, LL, LR, RL, RR }, node => Assert.True(node.IsKnown));

            // A refused pick does not use up the choice.
            Assert.Equal(new[] { ChoiceRefusal.UnknownNode, ChoiceRefusal.TooEarly, ChoiceRefusal.None }, run.Step((0, default), (0, LL), (0, L)));

            // The deadline and the ticks after it leave a pick alone.
            run.Until(4050);
            Refused(run, 3, L, ChoiceRefusal.TooLate);
            run.Until(4051);
            Refused(run, 3, L, ChoiceRefusal.TooLate);
            Refused(run, 3, R, ChoiceRefusal.TooLate);
            run.Until(10_850);
            Assert.Equal(R, run.State.Of(3).Picked);

            // An upgrade must hang on the branch this seat has. The refusal leaves the choice open.
            Refused(run, 3, LL, ChoiceRefusal.OtherBranch);
            Refused(run, 3, LR, ChoiceRefusal.OtherBranch);
            Refused(run, 0, RR, ChoiceRefusal.OtherBranch);
            Refused(run, 3, L, ChoiceRefusal.TooLate);
            Assert.Equal(new[] { ChoiceRefusal.OtherBranch, ChoiceRefusal.None, ChoiceRefusal.AlreadyPicked, ChoiceRefusal.AlreadyPicked },
                run.Step((3, LL), (3, RR), (3, RL), (3, LL)));
            Assert.Equal(new[] { ChoiceRefusal.None }, run.Step((0, LR)));
            run.Until(11_300);
            Refused(run, 3, RL, ChoiceRefusal.TooLate);
            run.Until(27_000);
            Assert.Equal((RR, RR), (run.State.Of(3).Picked, run.State.Of(3).Active));
            Assert.Equal((LR, LR), (run.State.Of(0).Picked, run.State.Of(0).Active));
            Assert.Equal(new[] { (3650, 3, (ChoiceNode?)R), (3651, 0, L), (10_850, 3, RR), (10_851, 0, LR) }, run.Of(Picked));
            Assert.DoesNotContain(run.Of(Defaulted), x => x.Seat is 0 or 3);
        }

        private static void Refused(ChoiceRun run, int seat, ChoiceNode node, ChoiceRefusal why)
        {
            // Also in the tick of the deadline itself, whether the clock has run in it yet or not.
            foreach (var state in new[] { run.State, run.State.Advance(run.Tick).Next })
            {
                var turn = state.Pick(run.Tick, seat, node);
                Assert.Equal((node, why), (node, turn.Refusal));
                Assert.Empty(turn.Events);
                Assert.Equal(Everything(state), Everything(turn.Next));
            }
        }

        [Fact]
        public void Left_at_the_deadline()
        {
            // Seat 1 picks both, seat 4 only the branch, seat 5 only the upgrade, the others nothing.
            var run = new ChoiceRun().Until(4049);
            Assert.Equal(new[] { ChoiceRefusal.None, ChoiceRefusal.None }, run.Step((1, R), (4, R)));
            Assert.Equal(new ChoiceNode?[] { null, R, null, null, R, null }, PickedNodes(run));

            // A pick in the tick of the deadline is too late (T22 of the spec): left, once.
            Assert.Equal(new[] { ChoiceRefusal.TooLate }, run.Step((2, R)));
            Assert.Equal(new ChoiceNode?[] { L, R, L, L, R, L }, PickedNodes(run));
            Assert.Equal(new[] { (4050, 0, (ChoiceNode?)L), (4050, 2, L), (4050, 3, L), (4050, 5, L) }, run.Of(Defaulted));

            run.Until(11_249);
            Assert.Equal(new ChoiceNode?[] { L, R, L, L, R, L }, PickedNodes(run));
            Assert.Equal(new[] { ChoiceRefusal.None, ChoiceRefusal.None }, run.Step((1, RR), (5, LR)));
            Assert.Equal(new ChoiceNode?[] { L, RR, L, L, R, LR }, PickedNodes(run));
            Assert.Equal(new[] { ChoiceRefusal.TooLate }, run.Step((4, RR)));

            // The left upgrade of the seat's own branch.
            var final = new ChoiceNode?[] { LL, RR, LL, LL, RL, LR };
            Assert.Equal(final, PickedNodes(run));
            Assert.Equal(new[] { (11_250, 0, (ChoiceNode?)LL), (11_250, 2, LL), (11_250, 3, LL), (11_250, 4, RL) }, run.Of(Defaulted).Skip(4));

            run.Until(27_000);
            Assert.Equal(final, PickedNodes(run));
            Assert.All(run.Log.Where(x => x.Event.Node != null), x => Assert.Equal(x.Tick < 10_800 ? ChoiceTier.Branch : ChoiceTier.Upgrade, x.Event.Tier));
            Assert.Equal(8, run.Of(Defaulted).Length);

            // In a match the clock runs on every tick. If it ever misses the deadline, it catches up instead of leaving no choice.
            var late = default(ChoiceState).Advance(4051);
            Assert.Equal(Enumerable.Repeat((ChoiceNode?)L, 6), Enumerable.Range(0, 6).Select(s => late.Next.Of(s).Picked));
            var both = default(ChoiceState).Advance(11_251);
            Assert.Equal(Enumerable.Repeat((ChoiceNode?)LL, 6), Enumerable.Range(0, 6).Select(s => both.Next.Of(s).Picked));
        }

        [Fact]
        public void Waits_for_the_cast()
        {
            // Seat 0 is in a cast up to tick 3719, seat 1 is not, seat 2 begins one just after the pick was applied.
            var run = new ChoiceRun().Until(3650);
            run.Casting.Add(0);
            run.Step((0, R), (1, R), (2, L));
            run.Casting.Add(2);
            Assert.Equal((R, (ChoiceNode?)null), (run.State.Of(0).Picked!.Value, run.State.Of(0).Active));
            Assert.Equal((R, (ChoiceNode?)R), (run.State.Of(1).Picked!.Value, run.State.Of(1).Active));
            while (run.Tick < 3720)
            {
                run.Step();
                Assert.Null(run.State.Of(0).Active);
                Assert.Equal(L, run.State.Of(2).Active);
            }
            run.Casting.Remove(0);
            run.Step();
            Assert.Equal(R, run.State.Of(0).Active);
            run.Casting.Add(0);
            run.Until(4000);

            // Once each, and with what is in effect from now on.
            Assert.Equal(new[] { (3650, 1, (ChoiceNode?)R), (3650, 2, L), (3720, 0, R) }, run.Of(Applied));

            // An upgrade waits in the same way, and the branch stays in effect meanwhile. The automatic pick waits too.
            run.Until(10_900);
            run.Step((0, RL));
            Assert.Equal((RL, R), (run.State.Of(0).Picked!.Value, run.State.Of(0).Active!.Value));
            run.Until(11_260);
            Assert.Equal((LL, L), (run.State.Of(2).Picked!.Value, run.State.Of(2).Active!.Value));
            Assert.Equal(R, run.State.Of(0).Active);
            run.Casting.Clear();
            run.Step();
            run.Until(12_000);
            Assert.Equal(new[] { (11_260, 0, (ChoiceNode?)RL), (11_260, 2, LL) }, run.Of(Applied).Where(x => x.Tick > 11_250));
            Assert.Equal((RL, LL), (run.State.Of(0).Active!.Value, run.State.Of(2).Active!.Value));

            // Both still waiting: they take effect together, with one event.
            var both = new ChoiceRun();
            both.Casting.Add(5);
            both.Until(11_251);
            Assert.Null(both.State.Of(5).Active);
            both.Casting.Clear();
            both.Step();
            Assert.Equal(new[] { (11_251, 5, (ChoiceNode?)LL) }, both.Of(Applied).Where(x => x.Seat == 5));

            // A pick changes nothing about what is in effect, only Apply does.
            var picked = default(ChoiceState).Pick(3600, 3, R).Next;
            Assert.Null(picked.Of(3).Active);
            Assert.Null(picked.Apply(3, true).Next.Of(3).Active);
            Assert.Equal(R, picked.Apply(3, false).Next.Of(3).Active);

            // Nothing picked, nothing to apply.
            var none = default(ChoiceState).Apply(3, false);
            Assert.Empty(none.Events);
            Assert.Null(none.Next.Of(3).Active);
        }

        [Fact]
        public void Cooldowns_keep_their_fraction()
        {
            foreach (var (left, before, after, expected) in new[]
            {
                (100, 200, 300, 150), (150, 300, 200, 100), (200, 200, 300, 300),
                (1, 300, 200, 1), (1, 200, 300, 2), (2, 300, 200, 2), (3, 300, 200, 2), (4, 300, 200, 3), // up, never down or nearest
                (1, 300, 1, 1), (299, 300, 1, 1), (77, 240, 240, 77), (240, 240, 240, 240),
                (1_000_000, 2_000_000, 1_000_000, 500_000), // the middle step does not fit an int
            })
            {
                var moved = CooldownCarry.Carry(new AbilityState(1, 5000 + left, 5003), 5000, before, after);
                Assert.Equal((left, before, after, 5000 + expected), (left, before, after, moved.NextChargeTick));
                Assert.Equal((1, 5003), (moved.Charges, moved.NextCastTick));
            }

            // Any number of charges stays, also with the count running or not, and a full button stays full.
            foreach (int charges in new[] { 0, 1, 2, 3 })
            {
                var running = CooldownCarry.Carry(new AbilityState(charges, 5100, 4000), 5000, 200, 100);
                Assert.Equal((charges, 5050, 4000), (running.Charges, running.NextChargeTick, running.NextCastTick));
                var full = CooldownCarry.Carry(new AbilityState(charges, 0, 5009), 5000, 200, 100);
                Assert.Equal((charges, 0, 5009), (full.Charges, full.NextChargeTick, full.NextCastTick));
            }

            // A charge that is due on this tick or before it stays due, and is not pushed away.
            Assert.Equal(5000, CooldownCarry.Carry(new AbilityState(0, 5000, 0), 5000, 200, 300).NextChargeTick);
            Assert.Equal(4999, CooldownCarry.Carry(new AbilityState(0, 4999, 0), 5000, 200, 300).NextChargeTick);
            Assert.Equal(4990, CooldownCarry.Carry(new AbilityState(0, 4990, 0), 5000, 200, 300).NextChargeTick);

            Assert.Throws<ArgumentOutOfRangeException>("tick", () => CooldownCarry.Carry(default, -1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>("oldCooldown", () => CooldownCarry.Carry(default, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>("newCooldown", () => CooldownCarry.Carry(default, 0, 1, 0));
        }

        [Fact]
        public void State()
        {
            Assert.Equal(WorldState.SeatCount, ChoiceState.SeatCount);

            // A node is equal to itself only.
            var nodes = new[] { L, R, LL, LR, RL, RR };
            for (int i = 0; i < nodes.Length; i++)
            for (int j = 0; j < nodes.Length; j++)
                Assert.Equal((i == j, i != j, i == j), (nodes[i] == nodes[j], nodes[i] != nodes[j], nodes[i].Equals((object)nodes[j])));

            // Every state a seat can be in, on every seat. The checksum has every field, in the written order.
            var checksums = new Dictionary<string, ulong>();
            for (int seat = 0; seat < ChoiceState.SeatCount; seat++)
            foreach (var picked in new ChoiceNode?[] { null, L, R, LL, LR, RL, RR })
            foreach (int applied in new[] { 0, 1, 2 }) // how many tiers of it are in effect
            {
                if (applied > (picked == null ? 0 : picked.Value.Upgrade == null ? 1 : 2)) continue;
                var state = default(ChoiceState);
                if (picked is ChoiceNode node)
                {
                    state = state.Pick(3600, seat, new ChoiceNode(node.Branch)).Next;
                    if (applied >= 1) state = state.Apply(seat, false).Next;
                    if (node.Upgrade != null) state = state.Pick(10_800, seat, node).Next;
                    if (applied == 2) state = state.Apply(seat, false).Next;
                }
                var active = applied == 0 ? null : applied == 1 ? new ChoiceNode(picked!.Value.Branch) : picked;
                Assert.Equal((picked, active), (state.Of(seat).Picked, state.Of(seat).Active));

                var byHand = new StateHasher();
                byHand.AddLength(6);
                for (int s = 0; s < 6; s++)
                foreach (var part in new[] { s == seat ? picked : null, s == seat ? active : null })
                {
                    byHand.Add(part.HasValue);
                    if (part is not ChoiceNode n) continue;
                    byHand.Add((int)n.Branch);
                    byHand.Add(n.Upgrade.HasValue);
                    if (n.Upgrade is ChoiceSide upgrade) byHand.Add((int)upgrade);
                }
                Assert.Equal(byHand.Checksum, Checksum(state));
                checksums[Everything(state)] = Checksum(state);
            }
            Assert.Equal(1 + 6 * 16, checksums.Count);
            Assert.Equal(checksums.Count, checksums.Values.Distinct().Count());

            // Six players who press at random, against six matches with one player each.
            var random = new Random(43);
            int picks = 0;
            for (int match = 0; match < 20; match++)
            {
                var all = new ChoiceRun(3590);
                var alone = Enumerable.Range(0, 6).Select(_ => new ChoiceRun(3590)).ToArray();
                while (all.Tick < 11_260)
                {
                    int tick = all.Tick;
                    var pressed = new List<(int Seat, ChoiceNode Node)>();
                    for (int seat = 0; seat < 6; seat++)
                    {
                        if (random.Next(50) == 0)
                        {
                            if (!all.Casting.Remove(seat)) all.Casting.Add(seat);
                            if (!alone[seat].Casting.Remove(seat)) alone[seat].Casting.Add(seat);
                        }
                        if (random.Next(400) == 0)
                            pressed.Add((seat, new ChoiceNode((ChoiceSide)random.Next(1, 3), tick < 7000 ? null : (ChoiceSide)random.Next(1, 3))));
                    }

                    // A copy is a save: what comes later does not touch it, and it goes on in the same way.
                    var saved = all.State;
                    string before = Everything(saved);
                    var answers = all.Step(pressed.ToArray());
                    Assert.Equal(before, Everything(saved));
                    var again = saved.Advance(tick).Next;
                    foreach (var (seat, node) in pressed) again = again.Pick(tick, seat, node).Next;
                    for (int seat = 0; seat < 6; seat++) again = again.Apply(seat, all.Casting.Contains(seat)).Next;
                    Assert.Equal(Checksum(all.State), Checksum(again));

                    for (int seat = 0; seat < 6; seat++)
                    {
                        var mine = pressed.Where(p => p.Seat == seat).ToArray();
                        var answer = alone[seat].Step(mine);
                        Assert.Equal(answer, answers.Where((_, i) => pressed[i].Seat == seat));
                        picks += answer.Count(a => a == ChoiceRefusal.None);
                        Assert.Equal(alone[seat].State.Of(seat), all.State.Of(seat));
                    }
                }
                for (int seat = 0; seat < 6; seat++)
                    Assert.Equal(alone[seat].Log.Where(x => x.Event.Seat == seat).Select(Numbers), all.Log.Where(x => x.Event.Seat == seat).Select(Numbers));
            }
            Assert.True(picks > 100, $"Only {picks} picks.");

            // Wrong calls are the caller's mistake and do not pass in silence.
            foreach (int seat in new[] { -1, 6 })
            {
                Assert.Throws<ArgumentOutOfRangeException>("seat", () => default(ChoiceState).Of(seat));
                Assert.Throws<ArgumentOutOfRangeException>("seat", () => default(ChoiceState).Offer(3600, seat));
                Assert.Throws<ArgumentOutOfRangeException>("seat", () => default(ChoiceState).Pick(3600, seat, L));
                Assert.Throws<ArgumentOutOfRangeException>("seat", () => default(ChoiceState).Pick(0, seat, L));
                Assert.Throws<ArgumentOutOfRangeException>("seat", () => default(ChoiceState).Apply(seat, false));
                Assert.Throws<ArgumentOutOfRangeException>("seat", () => default(ChoiceState).Apply(seat, true));
            }
            Assert.Throws<ArgumentOutOfRangeException>("tick", () => default(ChoiceState).Advance(-1));
            Assert.Throws<ArgumentOutOfRangeException>("tick", () => default(ChoiceState).Pick(-1, 0, L));
            Assert.Throws<ArgumentOutOfRangeException>("tick", () => default(ChoiceState).Offer(-1, 0));
        }

        private static ChoiceNode?[] PickedNodes(ChoiceRun run) => Enumerable.Range(0, 6).Select(seat => run.State.Of(seat).Picked).ToArray();

        private static (int, ChoiceEventKind, int, ChoiceTier, ChoiceNode?) Numbers((int Tick, ChoiceEvent Event) x) =>
            (x.Tick, x.Event.Kind, x.Event.Seat, x.Event.Tier, x.Event.Node);

        private static string Everything(ChoiceState state) => string.Join(" ", Enumerable.Range(0, 6).Select(seat =>
        {
            var mine = state.Of(seat);
            return $"{mine.Picked?.Branch}.{mine.Picked?.Upgrade}/{mine.Active?.Branch}.{mine.Active?.Upgrade}";
        }));

        private static ulong Checksum(ChoiceState state)
        {
            var hasher = new StateHasher();
            state.WriteTo(hasher);
            return hasher.Checksum;
        }
    }
}
