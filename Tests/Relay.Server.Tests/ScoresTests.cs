using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>T-099: the table of all six. Takedowns, deaths and assists are public (R92, R115), a foe's last hits and all else only at the end.</summary>
    public class ScoresTests
    {
        private const int WestFang = 21;

        private static string Line(ScoreEntry e) => $"{e.Takedowns}/{e.Deaths}/{e.Assists} {(e.LastHits is int hits ? $"{hits}" : "-")}{(e.Final is FinalScore f ? $" {f.Damage}" : "")}";

        private static string[] Lines(ScoresMessage table) => table.Seats.Select(Line).ToArray();

        private static ScoresMessage[] Tables(RawClient client) => client.Received.OfType<ScoresMessage>().ToArray();

        /// <summary>
        /// Two of blue bring down one of red with the third hurting him, red takes a minion and a camp, a gate kills one that nobody hurt. Then blue wins.
        /// </summary>
        [Fact]
        public void Everybody_knows_what_he_may()
        {
            var units = new ScriptedUnits
            {
                EachTick = (world, tick) =>
                {
                    switch (world.Tick)
                    {
                        case 60: ScriptedUnits.Hit(world, tick, 1, 5, 300); break;
                        case 70: ScriptedUnits.Hit(world, tick, 3, 5, 100); break;
                        case 80: ScriptedUnits.Hit(world, tick, 2, 5, 5_000); break;
                        case 100: ScriptedUnits.Hit(world, tick, 4, ScriptedUnits.Spawn(world, Team.Blue, 40_000, 10_000), 5_000); break;
                        case 110: ScriptedUnits.Hit(world, tick, 1, ScriptedUnits.Spawn(world, Team.Red, -40_000, 10_000), 5_000); break;
                        case 120: ScriptedUnits.Hit(world, tick, 15, 3, 5_000); break;
                    }
                },
                AtTheEnd = (world, tick) => { if (world.Tick == 300) world.Status = MatchStatus.BlueWins; },
            };
            var rig = ScriptedUnits.Rig(units, players: 2, economy: new EconomyStage());
            var blue = rig.Seated(0, acknowledges: true);
            Assert.Equal(Enumerable.Repeat("0/0/0 0", 3).Concat(Enumerable.Repeat("0/0/0 -", 3)), Lines(Tables(blue).Single()));
            var red = rig.Seated(3, acknowledges: true);
            while (rig.Host.World.Tick < 200) rig.Run(5);

            Assert.Equal(new[] { "0/0/1 1", "1/0/0 0", "0/1/1 0", "0/0/0 -", "0/1/0 -", "0/0/0 -" }, Lines(Tables(blue)[^1]));
            Assert.Equal(new[] { "0/0/1 -", "1/0/0 -", "0/1/1 -", "0/0/0 1", "0/1/0 0", "0/0/0 0" }, Lines(Tables(red)[^1]));
            // The start, two deaths and the own minion. Nobody hears that something about the others has changed.
            Assert.Equal((4, 4), (Tables(blue).Length, Tables(red).Length));

            // Whoever comes later knows all of it at once.
            var late = rig.Seated(1, acknowledges: true);
            Assert.Equal(Lines(Tables(blue)[^1]), Lines(Tables(late).Single()));

            for (int seat = 0; seat < 6; seat++) rig.Host.World.Heroes[seat].RaiseTo(1 + seat);
            while (rig.Host.State != HostState.Done) rig.Run(5);
            foreach (var client in new[] { blue, red, late })
            {
                var last = Tables(client)[^1];
                Assert.True(last.IsFinal);
                // 300 against 25 armor is 240, and 100 is 80. His fountain gave him 88 back between the blows and he himself 1, so the last one took 880 - 320 + 89.
                Assert.Equal(new[] { "0/0/1 1 240", "1/0/0 0 649", "0/1/1 0 80", "0/0/0 1 0", "0/1/0 0 0", "0/0/0 0 0" }, Lines(last));
                Assert.Equal(Enumerable.Range(0, 6).Select(rig.Host.World.EconomyMemory.GoldOf), last.Seats.Select(s => s.Final!.Value.Gold));
                Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, last.Seats.Select(s => s.Final!.Value.Level));
                // Before the result, so whoever knows that one has the table too. And nothing final before the end.
                Assert.IsType<FinishMessage>(client.Received[^1]);
                Assert.Same(last, client.Received[^2]);
                Assert.Single(Tables(client), t => t.IsFinal);
            }
        }

        /// <summary>
        /// On one tick one of blue kills two of red and dies himself, and each death has its own helpers. Then a camp falls to both teams at once.
        /// </summary>
        [Fact]
        public void Much_on_one_tick()
        {
            var units = new ScriptedUnits
            {
                EachTick = (world, tick) =>
                {
                    if (world.Tick == 60)
                    {
                        ScriptedUnits.Hit(world, tick, 2, 4, 50);
                        ScriptedUnits.Hit(world, tick, 3, 5, 50);
                        ScriptedUnits.Hit(world, tick, 2, 5, 50);
                        ScriptedUnits.Hit(world, tick, 6, 1, 50);
                    }
                    if (world.Tick == 70)
                    {
                        ScriptedUnits.Hit(world, tick, 1, 4, 5_000);
                        ScriptedUnits.Hit(world, tick, 1, 5, 5_000);
                        ScriptedUnits.Hit(world, tick, 4, 1, 5_000);
                    }
                    if (world.Tick != 330) return; // the camps are there from 300 on
                    // Only from beside it does a hit hurt a camp.
                    foreach (int id in new[] { 2, 6 }) world.FindHero(id)!.Position = world.Camps[WestFang - EntityIds.FirstCamp].Place + new Vec2(id == 2 ? -1_500 : 1_500, 0);
                    ScriptedUnits.Hit(world, tick, 2, WestFang, 50_000);
                    ScriptedUnits.Hit(world, tick, 6, WestFang, 50_000);
                },
            };
            var rig = ScriptedUnits.Rig(units, players: 2, economy: new EconomyStage());
            var blue = rig.Seated(0, acknowledges: true);
            var red = rig.Seated(3, acknowledges: true);
            while (rig.Host.World.Tick < 360) rig.Run(5);
            Assert.Equal(new[] { "2/1/0 0", "0/0/2 1", "0/0/1 0", "1/1/0 -", "0/1/0 -", "0/0/1 -" }, Lines(Tables(blue)[^1]));
            Assert.Equal(new[] { "2/1/0 -", "0/0/2 -", "0/0/1 -", "1/1/0 0", "0/1/0 0", "0/0/1 1" }, Lines(Tables(red)[^1]));
        }

        [Fact]
        public void A_duel_has_no_table()
        {
            var rig = new HostRig();
            var client = rig.Seated(0, acknowledges: true);
            rig.Host.Stop();
            rig.Run(500);
            Assert.NotNull(client.Finish);
            Assert.Empty(Tables(client));
        }
    }
}
