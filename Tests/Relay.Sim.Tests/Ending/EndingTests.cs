using Relay.Sim;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.Ending.EndingRun;
using static Relay.Sim.Tests.World.TestField;

namespace Relay.Sim.Tests.Ending
{
    /// <summary>How a match ends in the real loop. Every case is played a second time with the teams swapped.</summary>
    public class EndingTests
    {
        private const int At1500 = 27_000, At1600 = 28_800;

        [Fact]
        public void Core_falls()
        {
            BothWays(run =>
            {
                run.Hurt(5, RedUpperGate, 2_400).Hurt(9, RedCore, 4_499).Hurt(12, RedCore, 1).Until(12);
                Assert.Equal((MatchStatus.Playing, 1), (run.Status, run.HpOf(RedCore)));

                // The last HP goes while the match is still full of things to come.
                run.World.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, default, Direction.From(new Vec2(1, 0)));
                run.Stand(0, 0, 0).Stand(3, 3_000, 0).Send(0, Verb.AttackTarget, RedLowerGate).Send(3, Verb.Move, x: 9_000);
                run.Hurt(13, BlueUpperGate, 2_400).Hurt(13, RedLowerGate, 2_400).Kill(14, 3).Shoot(1, RedLowerGate, 9_500);
                run.Until(1_000);
                Assert.Equal(new[] { "12 BlueWins" }, run.Log);
                Assert.Equal((13, 12, 12), (run.World.Tick, run.LastPayTick, run.Damage[^1].Tick));

                // Nothing pays, hurts, walks or flies any more. Only the clock goes on.
                var atTheEnd = run.World.Clone();
                Assert.Single(atTheEnd.FollowingShots);
                for (int i = 0; i < 200; i++)
                {
                    run.Send(0, Verb.Move, x: 500 + i).Send(3, Verb.AttackTarget, BlueUpperGate);
                    var tick = run.Step();
                    Assert.Empty(tick.Commands);
                    Assert.Equal(0, tick.Hits.Count + tick.Events.Count + tick.Deaths.Count + tick.Announcements.Count);
                }
                Assert.Equal(213, run.World.Tick);
                atTheEnd.Tick = run.World.Tick;
                Assert.Equal(TestWorlds.Checksum(atTheEnd), TestWorlds.Checksum(run.World));
                Assert.Equal((MatchStatus.BlueWins, 12), (run.Status, run.LastPayTick));
            }, isLate: false);

            // Both on one tick, also when one has lost much more than the other. One tick apart is a win.
            foreach (var (second, result) in new[] { (30, "30 Draw"), (31, "30 BlueWins") })
            {
                BothWays(run =>
                {
                    run.Hurt(5, RedUpperGate, 2_400).Hurt(5, BlueUpperGate, 2_400).Hurt(5, BlueLowerGate, 2_400).Hurt(6, BlueCore, 4_000);
                    run.Hurt(30, RedCore, 4_500).Hurt(second, BlueCore, 500).Until(100);
                    Assert.Equal(new[] { result }, run.Log);
                }, isLate: false);
            }

            // A gate and heroes do not end a match, however many are gone.
            BothWays(run =>
            {
                run.Hurt(5, RedUpperGate, 2_400).Hurt(6, RedLowerGate, 2_400).Hurt(7, RedCore, 4_499);
                for (int seat = 0; seat < 6; seat++) run.Kill(8, seat);
                run.Until(60);
                Assert.Empty(run.Log);
                Assert.Equal((MatchStatus.Playing, 60), (run.Status, run.World.Tick));
            }, isLate: false);
        }

        [Fact]
        public void Fifteen_minutes()
        {
            // A core is still immune on the tick on which its first gate falls, so hits on cores come at least one tick later.
            const int before = At1500 - 100, last = At1500 - 1;

            // Core HP decides, even against more in the gates.
            Ends("27000 BlueWins", run => run.Hurt(before, BlueUpperGate, 2_400).Hurt(before, BlueLowerGate, 2_400).Hurt(before, RedUpperGate, 2_400).Hurt(last, RedCore, 1));
            Ends("27000 RedWins", run => run.Hurt(before, BlueUpperGate, 2_400).Hurt(before, BlueLowerGate, 2_400).Hurt(before, RedUpperGate, 2_400)
                .Hurt(last, RedCore, 1).Hurt(last, BlueCore, 2));

            // Equal cores: the sum of both gates. One HP is enough, and it does not matter in which gate it is.
            Ends("27000 BlueWins", run => run.Hurt(last, RedLowerGate, 1));
            Ends("27000 BlueWins", run => run.Hurt(before, BlueUpperGate, 2_000).Hurt(last, RedUpperGate, 1_000).Hurt(last, RedLowerGate, 1_001));
            Ends("27000 RedWins", run => run.Hurt(before, BlueUpperGate, 2_400).Hurt(before, RedUpperGate, 1_200).Hurt(last, RedLowerGate, 1_199));

            // Nobody can win by standing in the ring too early or by one more hero alive.
            Ends("27000 BlueWins", run => run.Stand(3, 0, 0).Stand(4, 2_000, 0).Kill(before, 0).Hurt(last, RedLowerGate, 1));

            // The core falls on the last tick of normal play: that counts, whoever was ahead.
            Ends("26999 RedWins", run => run.Hurt(before, BlueUpperGate, 2_400).Hurt(before, RedUpperGate, 2_400).Hurt(before + 1, RedCore, 4_000).Hurt(last, BlueCore, 4_500));
            Ends("26999 Draw", run => run.Hurt(before, BlueUpperGate, 2_400).Hurt(before, RedUpperGate, 2_400).Hurt(last, RedCore, 4_500).Hurt(last, BlueCore, 4_500));

            // The same blow one tick later finds the time over. So red, who had more left, wins, although his core would be gone.
            Ends("27000 RedWins", run => run.Hurt(before, BlueUpperGate, 2_400).Hurt(before, RedUpperGate, 2_400).Hurt(before + 1, BlueCore, 1).Hurt(At1500, RedCore, 4_500));
            Ends("27000 overtime", run => run.Hurt(before, BlueUpperGate, 2_400).Hurt(before, RedUpperGate, 2_400).Hurt(At1500, RedCore, 4_500).Hurt(At1500, BlueCore, 4_500));
            Ends("27000 overtime", run => run.Hurt(At1500, RedLowerGate, 1));

            // Shots in the air. One lands on its fifth tick, the one on which it is fired included. Alone it does 150, and 56 against 14 * 12 armor.
            foreach (var (fired, result) in new[] { (At1500 - 5, "27000 BlueWins"), (At1500 - 4, "27000 overtime"), (At1500 - 1, "27000 overtime") })
            {
                BothWays(run =>
                {
                    run.Stand(0, 46_000, -36_000).Until(fired);
                    run.Shoot(0, RedLowerGate, 6_900).Until(At1500 + 20);
                    Assert.Equal(new[] { result }, run.Log);
                    Assert.Equal(result == "27000 overtime" ? 2_400 : 2_400 - 56, run.HpOf(RedLowerGate));
                    if (run.Damage.Count > 0) Assert.Equal((At1500 - 1, RedLowerGate, 56), Assert.Single(run.Damage));
                    Assert.Empty(run.World.FollowingShots);
                });
            }

            // Heroes who hit a gate on both sides all the time, to the very end. Not one HP goes from 15:00 on.
            BothWays(run =>
            {
                run.Stand(0, 46_000, 23_000).Stand(3, -46_000, 23_000).Until(At1500 - 90);
                run.Send(0, Verb.AttackTarget, RedUpperGate).Send(3, Verb.AttackTarget, BlueUpperGate).Until(At1500);
                int left = run.HpOf(RedUpperGate), attacks = run.AttacksStarted;
                Assert.InRange(left, 1, 2_399);
                Assert.Equal(left, run.HpOf(BlueUpperGate));
                run.Until(At1600 + 10);
                Assert.True(run.AttacksStarted > attacks + 50);
                Assert.Equal((left, left), (run.HpOf(RedUpperGate), run.HpOf(BlueUpperGate)));
                Assert.All(run.Damage, d => Assert.True(d.Tick < At1500));
                Assert.Equal(new[] { "27000 overtime", "28800 Draw" }, run.Log);
            });

            static void Ends(string result, Func<EndingRun, EndingRun> prepare) => BothWays(run =>
            {
                prepare(run).Until(At1500 + 1);
                Assert.Equal(new[] { result }, run.Log);
                Assert.True(run.Status == MatchStatus.Overtime || run.World.IsOver);
            });
        }

        [Fact]
        public void Overtime()
        {
            // Whoever is in the ring at 15:00 counts from that very tick, but not from before it.
            BothWays(run =>
            {
                run.Stand(0, 0, 0).Until(At1600 + 1);
                Assert.Equal(new[] { "27000 overtime", "27000 ring Blue", "27149 BlueWins" }, run.Log);
                Assert.Equal(27_150, run.World.Tick);
            });

            // T14: contested after 4.9 s. Everything starts again.
            BothWays(run =>
            {
                run.Stand(0, 0, 0).Until(At1500 + 147);
                Assert.Equal((Team.Blue, 147), (run.RingHolder, run.World.EndingMemory.Ring.Ticks));
                run.Stand(4, 2_000, 0).Until(At1500 + 148).Leave(4);
                Assert.Equal((null, 0), (run.RingHolder, run.World.EndingMemory.Ring.Ticks));
                run.Until(At1600 + 1);
                Assert.Equal(new[] { "27000 overtime", "27000 ring Blue", "27147 ring nobody", "27148 ring Blue", "27297 BlueWins" }, run.Log);
            });

            // Empty for one tick is a break too. The other team takes over at once. A friend who takes over goes on counting.
            BothWays(run =>
            {
                run.Stand(0, 0, 0).Until(At1500 + 149).Leave(0).Until(At1500 + 150);
                run.Stand(0, 0, 0).Until(At1500 + 200).Leave(0).Stand(3, 0, 0).Until(At1500 + 300);
                run.Leave(3).Stand(5, 1_000, 1_000).Until(At1600 + 1);
                Assert.Equal(new[]
                {
                    "27000 overtime", "27000 ring Blue", "27149 ring nobody", "27150 ring Blue", "27200 ring Red", "27349 RedWins",
                }, run.Log);
            });

            // The edge is inside, measured to the middle of the hero.
            foreach (var (x, y, isInside) in new[] { (3_000, 4_000, true), (0, -5_000, true), (5_000, 0, true), (3_000, 4_001, false), (-5_001, 0, false) })
            {
                BothWays(run =>
                {
                    run.Stand(1, x, y).Until(At1500 + 1);
                    Assert.Equal(isInside ? Team.Blue : (Team?)null, run.RingHolder);
                });
            }

            // Three against one is contested all the same, and then nobody wins.
            BothWays(run =>
            {
                run.Stand(0, 0, 0).Stand(1, 0, 2_000).Stand(2, 0, -2_000).Stand(3, 4_000, 0).Until(At1600 + 1);
                Assert.Equal(new[] { "27000 overtime", "28800 Draw" }, run.Log);
                Assert.Equal(At1600 + 1, run.World.Tick);
            });

            // The dead do not count: neither a body in the ring from before, nor someone who falls on this tick.
            BothWays(run =>
            {
                run.Stand(0, 0, 0).Stand(3, 2_000, 0).Stand(4, -2_000, 0).Kill(At1500 - 50, 3).Kill(At1500 + 100, 4).Until(At1600 + 1);
                Assert.Equal(new[] { "27000 overtime", "27100 ring Blue", "27249 BlueWins" }, run.Log);
            });

            // Falling on the tick that would have won is too early. Both dying together leaves nobody.
            BothWays(run =>
            {
                run.Stand(0, 0, 0).Kill(At1500 + 149, 0).Until(At1500 + 200);
                run.Stand(1, 0, 0).Stand(3, 2_000, 0).Kill(At1500 + 250, 1).Kill(At1500 + 250, 3).Until(At1600 + 1);
                Assert.Equal(new[] { "27000 overtime", "27000 ring Blue", "27149 ring nobody", "28800 Draw" }, run.Log);
            });

            // A capture has to be done on tick 28,799. One tick later the draw is there.
            foreach (var (enters, result) in new[] { (At1600 - 150, "28799 BlueWins"), (At1600 - 149, "28800 Draw") })
            {
                BothWays(run =>
                {
                    run.Until(enters).Stand(2, 0, 0).Until(At1600 + 50);
                    Assert.Equal(new[] { "27000 overtime", $"{enters} ring Blue", result }, run.Log);
                });
            }
            BothWays(run => Assert.Equal(new[] { "27000 overtime", "28800 Draw" }, run.Until(At1600 + 50).Log));

            // On foot: it counts from the tick on which the walk brings him in.
            BothWays(run =>
            {
                run.Stand(0, -8_000, 0).Until(At1500 + 10).Send(0, Verb.Move);
                while (!Ranges.InRange(default, run.Hero(0).Position, 5_000)) run.Until(run.World.Tick + 1);
                int inside = run.World.Tick - 1;
                Assert.InRange(inside, At1500 + 20, At1500 + 40);
                run.Until(At1600);
                Assert.Equal(new[] { "27000 overtime", $"{inside} ring Blue", $"{inside + 149} BlueWins" }, run.Log);
            });
        }

        [Fact]
        public void No_side_has_an_edge()
        {
            var results = new HashSet<string>();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                BothWays(run =>
                {
                    var random = new RandomStream(seed, "ending");
                    Damage(run, random);
                    while (!run.World.IsOver && run.World.Tick <= At1600)
                    {
                        for (int seat = 0; seat < 6; seat++)
                        {
                            if (random.Next(3) > 0) continue;
                            if (random.Next(2) == 0) run.Leave(seat);
                            else run.Stand(seat, 2_000 * (seat % 3 - 1) + (seat < 3 ? -500 : 500), 1_500 * random.Next(5) - 3_000);
                        }
                        if (random.Next(12) == 0) run.Kill(run.World.Tick + 3, random.Next(6));
                        run.Until(run.World.Tick + 1 + random.Next(200));
                    }
                    results.Add((run.World.Tick < At1500 ? "early " : run.World.Tick == At1500 + 1 ? "15:00 " : "ring ") + run.Status);
                });
            }
            foreach (string result in new[] { "early BlueWins", "early RedWins", "early Draw", "15:00 BlueWins", "15:00 RedWins", "ring BlueWins", "ring RedWins", "ring Draw" })
                Assert.Contains(result, results);

            // Half of them go to overtime.
            static void Damage(EndingRun run, RandomStream random)
            {
                const int first = At1500 - 190;
                run.Hurt(first, BlueLowerGate, 2_400).Hurt(first, RedLowerGate, 2_400);
                switch (random.Next(6))
                {
                    case 0: run.Hurt(first + 1 + random.Next(180), BlueCore, 4_500); break;
                    case 1: run.Hurt(first + 1 + random.Next(180), RedCore, 4_500); break;
                    case 2: run.Hurt(first + 9, RedCore, 4_500).Hurt(first + 9, BlueCore, 4_500); break;
                    case 3: run.Hurt(first + 9, RedCore, 1 + random.Next(3)).Hurt(first + 9, BlueCore, 1 + random.Next(3)); break;
                    default: run.Hurt(At1500, RedCore, 4_500).Hurt(first + 20, RedUpperGate, 700).Hurt(first + 60, BlueUpperGate, 700); break;
                }
            }
        }

        [Fact]
        public void The_ring_is_in_the_copy_and_in_the_checksum()
        {
            BothWays(run =>
            {
                run.Stand(0, 0, 0).Until(At1500 + 70);
                var copy = run.Copy();
                run.Until(At1500 + 71);
                Assert.Equal((70, 71), (copy.World.EndingMemory.Ring.Ticks, run.World.EndingMemory.Ring.Ticks));

                copy.Until(At1500 + 71);
                Assert.Equal(TestWorlds.Checksum(run.World), TestWorlds.Checksum(copy.World));
                Assert.Equal("27149 BlueWins", copy.Until(At1600).Log[^1]);

                var tried = new List<string>();
                Assert.Empty(StateFields.NotInChecksum(run.World.EndingMemory, () => TestWorlds.Checksum(run.World), tried));
                Assert.Contains("EndingState.Ring.Holder", tried);
                Assert.Contains("EndingState.Ring.Ticks", tried);
            });
        }
    }
}
