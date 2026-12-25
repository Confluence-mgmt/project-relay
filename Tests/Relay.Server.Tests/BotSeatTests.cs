using System.Diagnostics;
using System.Net;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Server.Tests
{
    /// <summary>Bots in the seats that nobody holds, from the options of the server to the result.</summary>
    public class BotSeatTests
    {
        // RELAY_BOT_MATCHES=10 plays more of them (scripts/remote.sh). The check plays one.
        private static readonly int Count = int.TryParse(Environment.GetEnvironmentVariable("RELAY_BOT_MATCHES"), out int count) ? count : 1;

        private readonly ITestOutputHelper _output;

        public BotSeatTests(ITestOutputHelper output) => _output = output;

        private static MatchMap Map => MatchMaps.FullCrossroads.Map;

        private static MatchSettings Settings(params string[] more) =>
            DevServer.Read(new[] { "--map", "full", "--bots", "regular", "--match", "7" }.Concat(more).ToArray(), out _, out _);

        /// <summary>One order every half second, by what is in the snapshot: the nearest enemy unit he sees, or up the road.</summary>
        private static Action<RawClient> Player(int seat)
        {
            int sequence = 0, next = 0;
            return client =>
            {
                if (client.Views.Count == 0 || client.Views[^1].Tick < next) return;
                var view = client.Views[^1];
                next = view.Tick + 15;
                if (view.Tick == 0 || !(view.Find(seat + 1) is HeroSnapshot me) || me.Hp == 0) return;
                // Home when hurt, as anybody would.
                if (me.Hp < me.MaxHp * 3 / 10)
                {
                    client.Order(++sequence, Verb.Move, x: me.Team == Team.Blue ? -68_000 : 68_000);
                    return;
                }
                var foes = view.Match!.Units.Where(u => u.Team == (me.Team == Team.Blue ? Team.Red : Team.Blue) && u.Hp > 0 && !EntityIds.IsStructure(u.Id)
                    && (u.Position - me.Position).Length < 9_000).ToList();
                if (foes.Count > 0) client.Order(++sequence, Verb.AttackTarget, target: foes.OrderBy(u => (u.Position - me.Position).LengthSquared).First().Id);
                else client.Order(++sequence, Verb.Move, x: 0, y: 26_000);
            };
        }

        [Fact]
        public void One_player_five_bots()
        {
            for (int seed = 1; seed <= Count; seed++)
            {
                var rig = new HostRig(Settings("--seed", $"{seed}"));
                rig.Run(1_000);
                Assert.Equal((HostState.Waiting, 0), (rig.Host.State, rig.Host.BotSeats.Count(b => b))); // nobody plays before he is there

                var client = rig.Seated(0, acknowledges: true);
                var play = Player(0);
                client.EachUpdate = c =>
                {
                    // A match has ten thousand messages.
                    if (c.Received.Count > 500) c.Received.RemoveRange(0, 400);
                    if (c.Packets.Count > 500) c.Packets.RemoveRange(0, 400);
                    if (c.Views.Count > 400) c.Views.RemoveRange(0, 200);
                    play(c);
                };
                Assert.Equal(new[] { false, true, true, true, true, true }, rig.Host.BotSeats);
                var world = rig.Host.World;
                var clock = Stopwatch.StartNew();
                while (rig.Host.State == HostState.Playing && world.Tick <= MatchClock.DrawTick) rig.Run(1_000);
                double each = clock.Elapsed.TotalMilliseconds / world.Tick;
                rig.Run(2_000);

                var replay = rig.Host.ToReplay();
                var orders = Enumerable.Range(0, 6).Select(seat => replay.Commands.Count(c => c.Stamped.Command.Seat == seat)).ToArray();
                _output.WriteLine($"seed {seed}: {rig.Host.Result?.Outcome} {rig.Host.Result?.Reason} at {world.Tick / 1_800}:{world.Tick / 30 % 60:00}, orders {string.Join(' ', orders)}, "
                    + $"levels {string.Join(' ', world.Heroes.Select(h => h.Level))}, recalls {replay.Commands.Count(c => c.Stamped.Command.Verb == Verb.Recall)}, {each:0.000} ms a tick with the client");

                Assert.True(world.IsOver && rig.Host.State == HostState.Done, string.Join("\n", rig.Log));
                Assert.True(rig.Host.Result!.Outcome is MatchOutcome.BlueWins or MatchOutcome.RedWins, $"{rig.Host.Result.Outcome}");
                Assert.Equal(rig.Host.Result.Outcome, client.Finish!.Outcome);
                Assert.All(orders, n => Assert.True(n * 180 > world.Tick, string.Join(' ', orders))); // one in six seconds, or somebody only stood there
                Assert.DoesNotContain(rig.Log, line => line.Contains("fail"));

                // Their orders are in the replay like his, and it leads to the same end without any bot.
                Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(replay.ToBytes(), out var read, out _));
                var verdict = ReplayVerifier.Verify(read!, RulesVersion.Current, MatchMaps.FullCrossroads);
                Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
            }
        }

        /// <summary>
        /// Beside each bot in the server sits its twin, who is lied to about everything that the player of that seat is not told: who the team does
        /// not see, and the cooldowns, orders and effects of everybody else. If one of them ever used such a thing, the two would part.
        /// </summary>
        [Fact]
        public void They_do_not_cheat()
        {
            const int Ticks = 7_200;
            var rig = new HostRig(Settings("--bots", "strong", "--seed", "5"));
            var client = rig.Connect(RawClient.JoinFor(0));
            client.EachUpdate = Player(0);
            var world = rig.Host.World;
            var twins = Enumerable.Range(1, 5).Select(seat => new MatchBots(Map, new[] { BotSeats.NewBot(seat, BotSkill.Strong, 5, 0) })).ToArray();
            var expected = Enumerable.Range(0, 6).Select(_ => new List<Command>()).ToArray();
            int thought = -1, compared = 0, seenFoes = 0, seenMinions = 0, seenCamps = 0;
            var lies = new Lies();
            var casts = new HashSet<(int Tick, int Id, int Slot)>();
            var known = new Dictionary<int, Relay.Sim.TeamView>();
            while (world.Tick < Ticks)
            {
                Assert.True(rig.Now < 2_000 || rig.Host.State == HostState.Playing, string.Join("\n", rig.Log)); // or this would never end
                if (world.Tick != thought)
                {
                    thought = world.Tick;
                    lies.Watch(world);
                    foreach (var twin in twins)
                    {
                        var bot = twin.Bots[0];
                        var told = bot.Looks(world.Tick) ? lies.For(world, bot.Seat) : world;
                        expected[bot.Seat].AddRange(twin.Think(told).Select(o => o.Command));
                    }
                    if (world.Tick % 5 == 0) known[world.Tick] = Relay.Sim.TeamView.Of(world, Map, Team.Blue);
                }
                rig.Run(5);
                if (client.Views.Count == 0 || !known.Remove(client.Views[^1].Tick, out var view)) continue;

                // And what the bots of blue are told at a moment is what is in the snapshot of that moment for the player beside them.
                compared++;
                var snapshot = client.Views[^1];
                var match = snapshot.Match!;
                foreach (var foe in view.Foes)
                {
                    seenFoes++;
                    var shown = snapshot.Find(foe.Id) ?? throw new Exception($"Hero {foe.Id} is hidden from the player on tick {view.Tick}.");
                    Assert.Equal((shown.Position, shown.Hp, shown.MaxHp, shown.Level), (foe.Place, foe.Hp, foe.MaxHp, foe.Level));
                    if (!(foe.Cast is SeenCast cast)) continue;
                    // The snapshot only shows where he looks. That he casts comes as an event, to whoever saw him begin.
                    Assert.Equal(shown.Facing, cast.Aim);
                    if (lies.SawStart(Team.Blue, foe.Id - 1, cast.StartTick)) casts.Add((cast.StartTick, foe.Id, (int)cast.Slot));
                }
                foreach (var minion in view.Minions)
                {
                    seenMinions++;
                    Assert.Contains(match.Units, u => IsAt(u, minion.Place) && u.Hp == minion.Hp && u.Kind == minion.Kind && (u.Team == Team.Blue) == minion.IsOwn);
                }
                foreach (var structure in view.Structures) Assert.Equal((structure.Place, structure.Hp), (match.Find(structure.Id)!.Value.Position, match.Find(structure.Id)!.Value.Hp));
                foreach (var camp in view.Camps)
                {
                    var timer = match.Timers.Single(t => t.CampId == camp.Id);
                    Assert.Equal((timer.Kind, timer.ReturnTick), (camp.Timer.Kind, camp.Timer.ReturnTick));
                    if (camp.Hp == 0) continue;
                    seenCamps++;
                    var shown = match.Find(camp.Id)!.Value;
                    Assert.True(IsAt(shown, camp.Place) && shown.Hp == camp.Hp);
                }
                Assert.Equal(Enumerable.Range(4, 3).Select(id => match.Returns.Any(r => r.HeroId == id)), view.FoeIsDead);
            }

            var commands = rig.Host.ToReplay().Commands.Select(c => c.Stamped.Command).ToArray();
            for (int seat = 1; seat < 6; seat++)
                Assert.Equal(expected[seat], commands.Where(c => c.Seat == seat && c.ClientTick < Ticks));
            var toldCasts = client.Received.OfType<CombatEventMessage>().Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (e.Tick, e.SourceId, e.Amount)).ToHashSet();
            // A charge that hits early counts its rest from there (ruling R71), and then says that it began up to 14 ticks sooner than it did.
            var untold = casts.Where(c => !toldCasts.Any(t => t.SourceId == c.Id && t.Amount == c.Slot && t.Tick - c.Tick is >= 0 and <= 14)).ToArray();
            Assert.True(untold.Length == 0, $"{untold.Length} of {casts.Count} casts were never told: {string.Join(' ', untold)}");
            string said = $"{compared} snapshots, {seenFoes} foes, {seenMinions} minions, {seenCamps} camps seen, {casts.Count} casts, {lies} told, {commands.Length} orders";
            _output.WriteLine(said);
            Assert.True(compared > 500 && seenFoes > 100 && seenMinions > 1_000 && seenCamps > 20 && casts.Count > 10 && lies.Casts > 0 && lies.Heroes > 1_000 && lies.Minions > 1_000, said);
        }

        /// <summary>Units are sent to the centimetre.</summary>
        private static bool IsAt(in UnitSnapshot unit, Vec2 place) => (unit.Position - place).LengthSquared <= 2 * 10 * 10;

        private sealed class Lies
        {
            public int Heroes { get; private set; }
            public int Minions { get; private set; }
            public int Casts { get; private set; }

            private readonly Dictionary<(Team, int Seat, int Tick), bool> _sight = new();

            /// <summary>Call it once per tick.</summary>
            public void Watch(WorldState world)
            {
                foreach (var hero in world.Heroes) _sight[(hero.Team == Team.Blue ? Team.Red : Team.Blue, hero.Seat, world.Tick)] = TeamSight.Sees(world, Map.Sight, hero.Team == Team.Blue ? Team.Red : Team.Blue, world.UnitAt(hero.Seat));
            }

            /// <summary>Whether this team could see this foe right after the tick on which he began to cast.</summary>
            public bool SawStart(Team team, int seat, int startTick) => _sight[(team, seat, startTick + 1)];

            public override string ToString() => $"{Heroes} lies about hidden heroes {Minions} about minions and {Casts} about casts that began unseen";

            public WorldState For(WorldState world, int seat)
            {
                var other = world.Clone();
                Team team = world.Heroes[seat].Team;
                foreach (var hero in other.Heroes)
                {
                    if (hero.Seat == seat) continue;
                    for (int slot = 0; slot < AbilitySlots.Count; slot++) hero.Abilities[slot] = new AbilityState(0, world.Tick + 77, world.Tick + 77);
                    hero.Order = OrderKind.Hold;
                    hero.OrderTargetId = EntityIds.None;
                    hero.MoveGoal = null;
                    hero.AttackReadyTick = world.Tick + 99;
                    hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, world.Tick + 30) };
                    if (hero.Team != team && hero.Cast is ActiveCast cast && !SawStart(team, hero.Seat, cast.StartTick))
                    {
                        Casts++;
                        hero.Cast = null;
                    }
                    if (hero.Team == team || !hero.IsAlive || TeamSight.Sees(world, Map.Sight, team, world.UnitAt(hero.Seat))) continue;
                    Heroes++;
                    hero.RaiseTo(6);
                    hero.Hp = 1;
                    Vec2 place = hero.Position;
                    hero.Position = CrossroadsMap.Spawns[hero.Seat];
                    if (TeamSight.Sees(other, Map.Sight, team, other.UnitAt(hero.Seat))) hero.Position = place;
                }
                int first = world.UnitCount - world.Minions.Length;
                for (int i = 0; i < world.Minions.Length; i++)
                {
                    if (world.Minions[i].Team == team || TeamSight.Sees(world, Map.Sight, team, world.UnitAt(first + i))) continue;
                    Minions++;
                    other.Minions[i].State = MinionState.Spawn(UnitKind.SiegeRam, world.Tick);
                }
                return other;
            }
        }

        [Fact]
        public void Comes_back()
        {
            var rig = new HostRig(Settings("--players", "2"));
            var stays = rig.Seat(3);
            var leaves = rig.Seat(0);
            stays.EachUpdate = Player(3);
            leaves.EachUpdate = Player(0);
            var world = rig.Host.World;
            Assert.Equal(new[] { false, true, true, false, true, true }, rig.Host.BotSeats);
            rig.Run(20_000);

            // Gone for a moment: his hero waits for him, and nobody else touches it.
            leaves.Channel.Close();
            rig.Run(4_500);
            Assert.False(rig.Host.TakenSeats[0]);
            Assert.False(rig.Host.BotSeats[0]);
            var again = rig.Seat(0);
            rig.Run(6_000);
            Assert.False(rig.Host.BotSeats[0]);
            Assert.Equal(0, OrdersSince(world.Tick - 250));

            // Gone for longer: a bot plays for him, from the sixth second on.
            again.Channel.Close();
            rig.Run(100);
            int left = world.Tick;
            rig.Run(4_000);
            Assert.False(rig.Host.BotSeats[0]);
            rig.Run(30_000);
            Assert.True(rig.Host.BotSeats[0]);
            Assert.InRange(OrdersSince(left), 5, 1_000);
            Assert.InRange(rig.Host.ToReplay().Commands.First(c => c.Stamped.Command.Seat == 0 && c.ReadTick > left).ReadTick, left + BotSeats.TakeOverTicks - 5, left + BotSeats.TakeOverTicks + 60);
            Assert.Equal(HostState.Playing, rig.Host.State);

            // Back: the seat is his again, at once and alone, with the hero as it is now. His own count from 1 is taken.
            var back = rig.Seat(0);
            int returned = world.Tick;
            Assert.False(rig.Host.BotSeats[0]);
            var goal = world.Heroes[0].Position + new Vec2(-1_500, 0);
            back.Order(1, Verb.Move, x: goal.X, y: goal.Y);
            rig.Run(1_000);
            var his = rig.Host.ToReplay().Commands.Where(c => c.Stamped.Command.Seat == 0 && c.ReadTick >= returned).ToArray();
            Assert.Equal((Verb.Move, goal.X, goal.Y), (Assert.Single(his).Stamped.Command.Verb, his[0].Stamped.Command.AimXMm, his[0].Stamped.Command.AimYMm));
            Assert.Equal(1, back.Views[^1].LastSequence);
            Assert.Equal(world.Heroes[0].Position, back.Views[^1].Find(1)!.Value.Position);
            Assert.Empty(back.Received.OfType<OrderRefusedMessage>());
            rig.Run(8_000);
            Assert.Single(rig.Host.ToReplay().Commands, c => c.Stamped.Command.Seat == 0 && c.ReadTick >= returned);

            // And whoever leaves a second time gets another bot. The replay does not mind any of it.
            back.Channel.Close();
            rig.Run(7_000);
            Assert.True(rig.Host.BotSeats[0]);
            var verdict = ReplayVerifier.Verify(rig.Host.ToReplay(), RulesVersion.Current, MatchMaps.FullCrossroads);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);

            int OrdersSince(int tick) => rig.Host.ToReplay().Commands.Count(c => c.Stamped.Command.Seat == 0 && c.ReadTick >= tick);
        }

        /// <summary>The bot plays without the setting of the player. He has it back as soon as his client says it, and the replay knows all of it.</summary>
        [Fact]
        public void The_bot_does_not_keep_his_settings()
        {
            var rig = new HostRig(Settings("--players", "2"));
            rig.Seat(3).EachUpdate = Player(3);
            var leaves = rig.Seat(0);
            rig.Run(200);
            leaves.Order(1, Verb.HitBack, 1);
            rig.Run(200);
            SeatState seat = rig.Host.World.Seats[0];
            Assert.True(seat.HitsBack);

            leaves.Channel.Close();
            rig.Run(4_000);
            Assert.Equal((false, true), (rig.Host.BotSeats[0], seat.HitsBack));
            rig.Run(3_000);
            Assert.Equal((true, false), (rig.Host.BotSeats[0], seat.HitsBack));
            rig.Run(3_000);
            Assert.Single(rig.Host.ToReplay().Commands, c => c.Stamped.Command.Seat == 0 && c.Stamped.Command.Verb == Verb.HitBack && c.Stamped.Command.TargetId == 0);

            var back = rig.Seat(0);
            back.Order(1, Verb.HitBack, 1);
            rig.Run(500);
            Assert.Equal((false, true), (rig.Host.BotSeats[0], seat.HitsBack));
            var verdict = ReplayVerifier.Verify(rig.Host.ToReplay(), RulesVersion.Current, MatchMaps.FullCrossroads);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

        [Fact]
        public void A_friend_takes_the_seat_of_a_bot_later()
        {
            var rig = new HostRig(Settings());
            rig.Seat(0).EachUpdate = Player(0);
            rig.Run(20_000);
            Assert.True(rig.Host.BotSeats[2]);
            var friend = rig.Seat(2);
            Assert.False(rig.Host.BotSeats[2]);
            friend.Order(1, Verb.Stop);
            rig.Run(200);
            Assert.Equal((Verb.Stop, 1), (rig.Host.ToReplay().Commands.Last(c => c.Stamped.Command.Seat == 2).Stamped.Command.Verb, friend.Views[^1].LastSequence));
        }

        /// <summary>With nobody left it is no match, bots or not (SPEC section 22: void after 30 seconds).</summary>
        [Fact]
        public void Bots_alone_do_not_go_on()
        {
            var rig = new HostRig(Settings());
            var only = rig.Seat(0);
            rig.Run(3_000);
            only.Channel.Close();
            rig.Run(29_000);
            Assert.Equal(HostState.Playing, rig.Host.State);
            rig.Run(2_000);
            Assert.Equal((MatchOutcome.Void, FinishReason.Abandoned), (rig.Host.Result!.Outcome, rig.Host.Result.Reason));
        }

        [Fact]
        public void Heroes_by_name()
        {
            HeroDef jinwoo = JinwooKit.Hero, braum = BraumKit.Hero, kite = KiteKit.Hero;
            // Three different ones a team unless somebody says otherwise.
            Assert.Equal(new[] { jinwoo, braum, kite, jinwoo, braum, kite }, Settings().Heroes);
            Assert.Equal(Settings().Heroes, new MatchSettings { Bots = BotSkill.Regular }.Heroes);
            Assert.Equal(new[] { kite, kite, jinwoo, kite, kite, jinwoo }, Settings("--heroes", "kite,kite,jinwoo").Heroes);
            Assert.Equal(new[] { braum, jinwoo, kite, kite, braum, jinwoo }, Settings("--heroes", "braum,jinwoo,kite,kite,braum,jinwoo").Heroes);
            Assert.Equal(new[] { JinwooKit.Practice, BraumKit.Practice, KiteKit.Practice }, Settings("--kit", "practice").Heroes.Take(3));
            // Without bots all is as it was.
            var duel = DevServer.Read(Array.Empty<string>(), out int port, out _);
            Assert.Equal((47600, 2, null), (port, duel.StartPlayers, duel.Bots));
            Assert.Equal(Enumerable.Repeat(jinwoo, 6), duel.Heroes);
            Assert.Equal(Enumerable.Repeat(JinwooKit.Practice, 6), DevServer.Read(new[] { "--kit", "practice" }, out _, out _).Heroes);

            var rig = new HostRig(Settings("--heroes", "kite,braum,jinwoo"));
            Assert.Equal(new[] { kite, braum, jinwoo, kite, braum, jinwoo }, rig.Host.World.Heroes.Select(h => h.Def));
        }

        [Theory]
        [InlineData("--bots", "godlike")]
        [InlineData("--heroes", "jinwoo,braum")]
        [InlineData("--heroes", "jinwoo,braum,vex")]
        [InlineData("--map", "duel")] // no roads, no gates: they would not know what to do
        public void Refuses_what_makes_no_match(params string[] options) =>
            Assert.Throws<ArgumentException>(() => new MatchHost(Settings(options)));

        /// <summary>A mistake in a bot costs its orders and not the match. It is said once for each.</summary>
        [Fact]
        public void A_bot_that_breaks_does_not_break_the_match()
        {
            var log = new List<string>();
            // On a map without roads every look of a bot throws.
            var bots = new BotSeats(MatchMaps.Crossroads.Map, BotSkill.Regular, 1, log.Add);
            var world = new WorldState(1, Settings().Heroes);
            for (int i = 0; i < 3; i++) Assert.Empty(bots.Think(world, new bool[6]));
            for (int seat = 0; seat < 6; seat++) Assert.Single(log, line => line.StartsWith($"The bot in seat {seat} failed on tick 0"));
        }

        /// <summary>One bot throws whenever it looks. The others give exactly the orders they give without it.</summary>
        [Theory]
        [InlineData(1)] // the first one asked
        [InlineData(3)] // the first of its team
        [InlineData(5)]
        public void The_other_four_go_on(int broken)
        {
            var log = new List<string>();
            var isHeld = new[] { true, false, false, false, false, false };
            BotPlayer Make(int seat, int turn, bool isBroken) => isBroken
                ? new BotPlayer(seat, MatchBots.RoleOf(seat), BotSkill.Regular, 1, "broken", new[] { new Broken() }) : BotSeats.NewBot(seat, BotSkill.Regular, 1, turn);
            var bots = new BotSeats(Map, BotSkill.Regular, 1, log.Add, (seat, turn) => Make(seat, turn, seat == broken));
            var twins = Enumerable.Range(1, 5).Where(s => s != broken).Select(s => new MatchBots(Map, new[] { Make(s, 0, false) })).ToArray();
            var simulation = new Simulation(1, Settings().Heroes, Map);
            var orders = new int[6];
            for (int tick = 0; tick < 900; tick++)
            {
                var expected = twins.SelectMany(t => t.Think(simulation.World)).Select(o => o.Command).ToArray();
                var given = bots.Think(simulation.World, isHeld);
                Assert.Equal(expected, given.Select(o => o.Command));
                foreach (var order in given) orders[order.Command.Seat]++;
                simulation.Step(given);
            }
            for (int seat = 1; seat < 6; seat++) Assert.True(seat == broken ? orders[seat] == 0 : orders[seat] > 3, string.Join(' ', orders));
            Assert.Single(log, line => line.Contains("failed"));
            Assert.Contains(log, line => line.StartsWith($"The bot in seat {broken} failed on tick 0") && line.Contains("on purpose"));
            // A tool has nobody to protect, and wants to know.
            Assert.Throws<InvalidOperationException>(() => new MatchBots(Map, new[] { Make(1, 0, true) }).Think(new Simulation(1, Settings().Heroes, Map).World));
        }

        private sealed class Broken : IBotMode
        {
            public int Desire(BotScene scene) => throw new InvalidOperationException("on purpose");
            public BotWish Act(BotScene scene) => default;
        }

        /// <summary>The match that is only there to have everything compiled really plays, whatever the options, and leaves the real one alone.</summary>
        [Theory]
        [InlineData("--bots", "strong")]
        [InlineData("--kit", "practice", "--heroes", "kite,braum,jinwoo")]
        public void Warm_before_the_first_tick(params string[] more)
        {
            foreach (var settings in new[] { Settings(more), DevServer.Read(more.Where(o => o != "--bots" && o != "strong").ToArray(), out _, out _) })
            {
                var tried = WarmStart.Play(settings);
                Assert.Equal((WarmStart.Ticks, settings.Bots == null ? 0 : 5), (tried.World.Tick, tried.BotSeats.Count(b => b)));
                Assert.Equal(settings.Heroes, tried.World.Heroes.Select(h => h.Def));
                Assert.Equal(settings.Map, tried.Map);
            }
            var world = new HostRig(Settings(more)).Host.World;
            Assert.Equal((0, new WorldState(1, Settings(more).Heroes).Heroes[0].Position), (world.Tick, world.Heroes[0].Position));
        }

        /// <summary>The server itself does it, with the heroes and bots of its match, and before the port is open: here that is taken, and it was ready all the same.</summary>
        [Fact]
        public void The_server_warms_up_before_it_listens()
        {
            using var other = new UdpDevListener(new IPEndPoint(IPAddress.Loopback, 0));
            var before = Console.Out;
            var said = new StringWriter();
            Console.SetOut(TextWriter.Synchronized(said));
            try
            {
                Assert.Equal(1, DevServer.Run(new[] { "--port", $"{other.LocalEndPoint.Port}", "--map", "full", "--bots", "strong", "--heroes", "kite,braum,jinwoo,braum,kite,jinwoo" }));
            }
            finally
            {
                Console.SetOut(before);
            }
            Assert.Contains($"ready after {WarmStart.Ticks} ticks of trying out with Kite Braum Jinwoo Braum Kite Jinwoo and 5 bots", said.ToString());
        }
    }
}
