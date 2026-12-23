using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>What a player hears about camps, gold and the match: only what he may know, all of it, once and in order.</summary>
    public class AnnouncementTests
    {
        private const int WestFang = 21, EastShell = 25, BlueCore = 11;

        [Fact]
        public void Heard_once()
        {
            const int first = 330, second = 360;
            Vec2 circle = CrossroadsMap.Camps[4].Home, fountain = new Vec2(68_000, 0);
            var units = new ScriptedUnits
            {
                AtTheEnd = (world, tick) =>
                {
                    if (world.Tick is not (first or second)) return;
                    void Say(MatchEventKind kind, int unit = 0, int other = 0, int amount = 0, Vec2 place = default, Team? team = null) => tick.Announce(world, kind, unit, other, amount, place, team);
                    Say(MatchEventKind.CampWoke, WestFang, 1);
                    Say(MatchEventKind.CampWoke, WestFang, 6);
                    Say(MatchEventKind.CampWoke, EastShell, 4);
                    Say(MatchEventKind.SlamStarted, EastShell, amount: 400, place: circle);
                    Say(MatchEventKind.SlamLanded, EastShell, place: circle);
                    Say(MatchEventKind.CampGaveUp, WestFang);
                    Say(MatchEventKind.CampGotHome, EastShell);
                    Say(MatchEventKind.Healed, 1, WestFang, 144);
                    Say(MatchEventKind.Healed, 1, BlueCore, 120);
                    Say(MatchEventKind.Healed, 5, EastShell, 145); // blue sees him, but not the camp
                    Say(MatchEventKind.GoldEarned, 1, WestFang, 80);
                    Say(MatchEventKind.GoldEarned, 1, 0, 1);
                    Say(MatchEventKind.GoldEarned, 2, 6, 120);
                    Say(MatchEventKind.LevelReached, 4, amount: 1);
                    Say(MatchEventKind.HeroFell, 6, amount: 700);
                    Say(MatchEventKind.Spawned, world.Minions[0].Id, place: world.Minions[0].Place, team: Team.Blue);
                    Say(MatchEventKind.Removed, world.Minions[0].Id);
                    Say(MatchEventKind.Removed, WestFang);
                    Say(MatchEventKind.Spawned, 6, place: fountain, team: Team.Red);
                    Say(MatchEventKind.OvertimeStarted);
                    Say(MatchEventKind.RingChanged, team: Team.Blue);
                    Say(MatchEventKind.RingChanged);
                    Say(MatchEventKind.MatchEnded, amount: (int)MatchStatus.BlueWins, team: Team.Blue);
                },
            };
            var rig = ScriptedUnits.Rig(units, players: 4);
            var world = rig.Host.World;
            // A bad line loses, repeats and overtakes. The player must not notice.
            var bad = new LinkConditions(delayMs: 40, jitterMs: 20, lossPerThousand: 200, reorderPerThousand: 100);
            var clients = new[] { 0, 1, 3, 4 }.Select(seat => rig.Connect(RawClient.JoinFor(seat), seat is 0 or 3 ? bad : null)).ToList();
            for (int i = 0; i < 400 && world.Tick == 0; i++) rig.Run(50);
            world.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, new Vec2(-50_000, 0), Direction.From(new Vec2(1, 0)));
            world.Heroes[0].Position = CrossroadsMap.Camps[0].Home + new Vec2(1_500, 0);
            world.Heroes[3].Position = circle + new Vec2(1_500, 0);
            world.Heroes[2].Position = new Vec2(-3_000, 0);
            world.Heroes[4].Position = default;
            for (int i = 0; i < 200 && world.Tick < 420; i++) rig.Run(100);
            rig.Run(3_000);

            var forAll = new (MatchEventKind, int, int, int, Vec2?, Team?)[]
            {
                (MatchEventKind.OvertimeStarted, 0, 0, 0, null, null), (MatchEventKind.RingChanged, 0, 0, 0, null, Team.Blue),
                (MatchEventKind.RingChanged, 0, 0, 0, null, null), (MatchEventKind.MatchEnded, 0, 0, 2, null, Team.Blue),
            };
            var blue = new (MatchEventKind, int, int, int, Vec2?, Team?)[]
            {
                // The second time it was someone blue does not see. That the camp woke it sees.
                (MatchEventKind.CampWoke, WestFang, 1, 0, null, null), (MatchEventKind.CampWoke, WestFang, 0, 0, null, null),
                (MatchEventKind.CampGaveUp, WestFang, 0, 0, null, null), (MatchEventKind.Healed, 1, WestFang, 144, null, null),
            };
            var fell = (MatchEventKind.HeroFell, 6, 0, 700, (Vec2?)null, (Team?)null);
            var red = new (MatchEventKind, int, int, int, Vec2?, Team?)[]
            {
                (MatchEventKind.CampWoke, EastShell, 4, 0, null, null), (MatchEventKind.SlamStarted, EastShell, 0, 400, circle, null), (MatchEventKind.SlamLanded, EastShell, 0, 0, circle, null),
                (MatchEventKind.CampGotHome, EastShell, 0, 0, null, null), (MatchEventKind.Healed, 5, EastShell, 145, null, null), (MatchEventKind.LevelReached, 4, 0, 1, null, null), fell, (MatchEventKind.Spawned, 6, 0, 0, fountain, Team.Red),
            };
            var expected = new[]
            {
                blue.Append((MatchEventKind.GoldEarned, 1, WestFang, 80, null, null)).Append(fell).Concat(forAll).ToArray(),
                blue.Append((MatchEventKind.GoldEarned, 2, 6, 120, null, null)).Append(fell).Concat(forAll).ToArray(),
                red.Concat(forAll).ToArray(),
                red.Concat(forAll).ToArray(),
            };
            for (int i = 0; i < clients.Count; i++)
            {
                var heard = clients[i].Received.OfType<AnnouncementMessage>().ToArray();
                Assert.Equal(expected[i].Concat(expected[i]), heard.Select(a => (a.Kind, a.UnitId, a.OtherId, a.Amount, a.Place, a.Team)));
                Assert.Equal(Enumerable.Range(1, heard.Length), heard.Select(a => a.Number));
                Assert.Equal(heard.Select((_, n) => n < heard.Length / 2 ? first : second), heard.Select(a => a.Tick));
            }

            // Who comes back later goes on in the numbers of his seat, and is not told the old ones again.
            clients[0].Channel.Close();
            rig.Run(500);
            var again = rig.Seated(0, acknowledges: true);
            Assert.Empty(again.Received.OfType<AnnouncementMessage>());
        }

        /// <summary>What is said while nobody sits there counts. Whoever comes later is not told, but he goes on in the numbers of the seat.</summary>
        [Fact]
        public void An_empty_seat_counts_on()
        {
            var units = new ScriptedUnits { AtTheEnd = (world, tick) => { if (world.Tick is 60 or 70 or 160) tick.Announce(world, MatchEventKind.HeroFell, 6, amount: 500); } };
            var rig = ScriptedUnits.Rig(units, players: 2);
            var first = rig.Seated(0, acknowledges: true);
            rig.Seated(3, acknowledges: true);
            for (int i = 0; i < 100 && rig.Host.World.Tick < 100; i++) rig.Run(100);
            var late = rig.Seated(1, acknowledges: true);
            for (int i = 0; i < 100 && rig.Host.World.Tick < 170; i++) rig.Run(100);
            Assert.Equal(new[] { (60, 1), (70, 2), (160, 3) }, first.Received.OfType<AnnouncementMessage>().Select(a => (a.Tick, a.Number)));
            Assert.Equal(new[] { (160, 3) }, late.Received.OfType<AnnouncementMessage>().Select(a => (a.Tick, a.Number)));
        }

        /// <summary>Nobody may be told of a new kind of announcement before someone has thought about who may know.</summary>
        [Fact]
        public void Every_kind_is_thought_of()
        {
            // The list in Heard_once, and RecallTests for the two of a recall. A new one has to be added there and to the filter of TeamView.
            Assert.Equal(16, Enum.GetValues<MatchEventKind>().Length);
        }
    }
}
