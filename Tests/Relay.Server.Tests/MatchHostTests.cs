using System.Diagnostics;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    public class MatchHostTests
    {
        private static MatchSettings Settings(int startPlayers = 1, int? tickLimit = null, int abandonTicks = 900) =>
            new() { MatchId = 7, StartPlayers = startPlayers, TickLimit = tickLimit ?? MatchReplay.MaxTicks, AbandonTicks = abandonTicks };

        [Fact]
        public void Matches_use_the_real_kit()
        {
            var real = new HostRig(Settings());
            Assert.All(real.Host.World.Heroes, h => Assert.Same(JinwooKit.Hero, h.Def));
            var practice = new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 1, PracticeKit = true });
            Assert.All(practice.Host.World.Heroes, h => Assert.Same(JinwooKit.Practice, h.Def));
            // Heroes chosen by hand win over the switch.
            var chosen = Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray();
            Assert.Same(chosen, new MatchSettings { PracticeKit = true, Heroes = chosen }.Heroes);

            // What the player notices: Q, W and E work at once in both, R only in practice.
            foreach (var rig in new[] { real, practice })
            {
                var player = rig.Seat(0);
                var verbs = new[] { Verb.CastR, Verb.CastW, Verb.CastE, Verb.CastQ };
                for (int i = 0; i < verbs.Length; i++)
                {
                    player.Order(i + 1, verbs[i], x: 1000);
                    rig.Run(2000); // each is over before the next
                }
                var started = player.Received.OfType<CombatEventMessage>().Where(e => e.Kind == SimEventKind.CastStarted).Select(e => (AbilitySlot)e.Amount);
                var refused = player.Received.OfType<OrderRefusedMessage>().Select(r => (r.Sequence, r.Reason));
                if (rig == practice)
                {
                    Assert.Equal(new[] { AbilitySlot.R, AbilitySlot.W, AbilitySlot.E, AbilitySlot.Q }, started);
                    Assert.Empty(refused);
                }
                else
                {
                    Assert.Equal(new[] { AbilitySlot.W, AbilitySlot.E, AbilitySlot.Q }, started);
                    Assert.Equal(new[] { (1, OrderRefusal.NotReady) }, refused);
                }
                Assert.Equal(started.OrderBy(s => s), Enum.GetValues<AbilitySlot>().Where(s => rig.Host.Tally.Casts(0, s) == 1));
                Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(rig.Host.ToReplay(), RulesVersion.Current, MatchMaps.Crossroads).Outcome);
            }
        }

        [Fact]
        public void Seats_and_refusals()
        {
            var rig = new HostRig();
            var players = Enumerable.Range(0, 5).Select(rig.Seat).ToList();
            Assert.Equal(new[] { true, true, true, true, true, false }, rig.Host.TakenSeats);

            void Refused(Message join, RefuseReason reason, JoinRefusal? told)
            {
                rig.Log.Clear();
                var client = rig.Connect(join);
                rig.Run(300);
                Assert.True(client.IsClosed, reason.ToString());
                Assert.Equal(told, (client.Received.SingleOrDefault() as JoinRefusedMessage)?.Reason);
                Assert.Contains(rig.Log, l => l.Contains(reason.ToString()));
            }

            var good = RawClient.JoinFor(5);
            Refused(RawClient.JoinFor(2), RefuseReason.SeatTaken, JoinRefusal.SeatTaken);
            Refused(new JoinMessage(good.Build + 1, good.RulesHash, 7, good.Token), RefuseReason.WrongBuild, JoinRefusal.WrongVersion);
            Refused(new JoinMessage(good.Build, good.RulesHash ^ 1, 7, good.Token), RefuseReason.WrongRules, JoinRefusal.WrongRules);
            Refused(RawClient.JoinFor(5, match: 8), RefuseReason.WrongMatch, JoinRefusal.WrongMatch);
            Refused(new JoinMessage(good.Build, good.RulesHash, 7, new byte[] { 6 }), RefuseReason.BadToken, JoinRefusal.BadToken);
            Refused(new JoinMessage(good.Build, good.RulesHash, 7, Array.Empty<byte>()), RefuseReason.BadToken, JoinRefusal.BadToken);
            Refused(new CommandMessage(7, new[] { new CommandIntent(1, 0, Verb.Stop, 0, 0, 0) }), RefuseReason.NotJoined, null);

            players.Add(rig.Seat(5));
            Refused(RawClient.JoinFor(5), RefuseReason.MatchFull, JoinRefusal.MatchFull);
            Assert.All(players, p => Assert.False(p.IsClosed));

            // 30 ticks and 15 snapshots in one second, for everybody.
            int tick = rig.Host.World.Tick;
            foreach (var player in players) player.Received.Clear();
            rig.Run(1000);
            Assert.Equal(30, rig.Host.World.Tick - tick);
            Assert.All(players, p => Assert.Equal(15, p.Snapshots.Count()));
        }

        [Fact]
        public void Another_protocol_version_is_refused()
        {
            var rig = new HostRig();
            var client = rig.Connect(null);
            client.EachUpdate = c => c.Channel.Send(ChannelLane.Reliable, new byte[] { MessageCodec.ProtocolVersion + 1, 1, 0, 0 });
            rig.Run(300);
            Assert.True(client.IsClosed);
            Assert.Contains(rig.Log, l => l.Contains(nameof(MessageRefusal.WrongVersion)));
        }

        [Fact]
        public void The_match_waits_for_its_players()
        {
            var rig = new HostRig(Settings(startPlayers: 2));
            var first = rig.Seat(0);
            // Too early, but the client keeps sending it, so it is not lost.
            first.EachUpdate = c => c.Order(1, Verb.Move, x: -60_000);
            rig.Run(1000);
            Assert.Equal(HostState.Waiting, rig.Host.State);
            Assert.Equal(0, rig.Host.World.Tick);
            Assert.All(first.Snapshots, s => Assert.Equal(0, s.LastSequence));

            rig.Seat(3);
            Assert.Equal(HostState.Playing, rig.Host.State);
            Assert.Equal(1, first.Snapshots.Last().LastSequence);
            Assert.True(rig.Host.World.Heroes[0].Position.X > -68_000);
        }

        [Fact]
        public void The_seat_comes_from_the_connection()
        {
            var rig = new HostRig();
            rig.Seat(0);
            rig.Seat(4).Order(1, Verb.Move, x: 0);
            rig.Run(200);
            Assert.Equal(OrderKind.Move, rig.Host.World.Heroes[4].Order);
            Assert.All(rig.Host.World.Heroes.Where(h => h.Seat != 4), h => Assert.Equal(OrderKind.None, h.Order));
        }

        [Fact]
        public void A_client_that_rejoins_can_give_orders_again()
        {
            var rig = new HostRig();
            rig.Seat(3);
            var old = rig.Seat(0);
            for (int i = 1; i <= 20; i++) { old.Order(i, Verb.Stop); rig.Run(40); }
            Assert.Equal(20, rig.Host.World.Seats[0].LastSequence);

            old.Channel.Close();
            rig.Run(100);
            Assert.False(rig.Host.TakenSeats[0]);

            // A new connection counts from 1 again and is told its own numbers.
            var back = rig.Seat(0);
            Assert.Equal(0, back.Snapshots.Last().LastSequence);
            back.Order(1, Verb.Hold);
            rig.Run(200);
            Assert.Equal(1, back.Snapshots.Last().LastSequence);
            Assert.Equal(OrderKind.Hold, rig.Host.World.Heroes[0].Order);
            Assert.Equal(21, rig.Host.World.Seats[0].LastSequence);
        }

        [Fact]
        public void A_jump_in_sequence_does_not_lock_the_seat()
        {
            var rig = new HostRig();
            rig.Seat(3);
            var jumper = rig.Seat(0);
            jumper.Order(int.MaxValue, Verb.Stop);
            rig.Run(200);
            Assert.True(jumper.IsClosed);
            Assert.Contains(rig.Log, l => l.Contains(nameof(RefuseReason.SequenceJump)));

            var back = rig.Seat(0);
            // Ten seconds of lost packets is a jump an honest client can make.
            back.Order(300, Verb.Hold);
            rig.Run(200);
            Assert.False(back.IsClosed);
            Assert.Equal(OrderKind.Hold, rig.Host.World.Heroes[0].Order);
        }

        [Fact]
        public void One_bad_client_does_not_disturb_the_others()
        {
            var rig = new HostRig();
            var good = rig.Seat(0);
            rig.Host.Add(new BrokenChannel(onPoll: true));
            rig.Host.Add(new BrokenChannel(onPoll: false));
            var flooder = rig.Seat(1);
            flooder.EachUpdate = c => { for (int i = 0; i < 100; i++) c.Order(1, Verb.Stop); };
            var garbage = rig.Seat(2);
            garbage.EachUpdate = c => c.Channel.Send(ChannelLane.Unreliable, new byte[] { 9, 9, 9 });
            var liar = rig.Seat(4);
            liar.Order(1, Verb.Stop, match: 99);
            var silent = rig.Connect(null);

            good.Received.Clear();
            int tick = rig.Host.World.Tick;
            good.EachUpdate = c => c.Order(1, Verb.Move, x: 0);
            rig.Run(12_000);

            Assert.Equal(360, rig.Host.World.Tick - tick);
            Assert.Equal(180, good.Snapshots.Count());
            Assert.False(good.IsClosed);
            Assert.All(new[] { flooder, garbage, liar, silent }, c => Assert.True(c.IsClosed));
            Assert.Equal(1, rig.Host.World.Seats[0].LastSequence);
            foreach (var reason in new[] { RefuseReason.Flood, RefuseReason.BadMessage, RefuseReason.WrongMatch, RefuseReason.NotJoined })
                Assert.Contains(rig.Log, l => l.Contains(reason.ToString()));
        }

        [Fact]
        public void A_crowd_at_the_door_is_turned_away()
        {
            var rig = new HostRig();
            rig.Seat(0);
            var crowd = Enumerable.Range(0, MatchHost.MaxUnseated + 5).Select(_ => rig.Connect(null)).ToList();
            rig.Run(300);
            Assert.Equal(5, crowd.Count(c => c.IsClosed));
        }

        [Fact]
        public void The_side_without_a_hero_loses_and_everyone_is_told_once()
        {
            var rig = new HostRig(Settings(startPlayers: 2));
            var red = rig.Seat(3);
            var blue = rig.Seat(0);
            rig.Host.World.Heroes[3].Position = new Vec2(-67_000, 2000);
            rig.Host.World.Heroes[3].Hp = 150;
            blue.Order(1, Verb.AttackTarget, target: 4);
            rig.Run(4000);

            Assert.Equal(HostState.Done, rig.Host.State);
            Assert.Equal((MatchOutcome.BlueWins, FinishReason.HeroDefeated), (rig.Host.Result!.Outcome, rig.Host.Result.Reason));
            Assert.All(new[] { red, blue }, c =>
            {
                Assert.True(c.IsClosed);
                Assert.Equal(MatchOutcome.BlueWins, c.Finish!.Outcome);
                Assert.Equal(c.Finish.Tick, c.Snapshots.Last().Tick);
                Assert.Equal(0, c.Snapshots.Last().Find(4)!.Value.Hp);
                Assert.Equal(new[] { 100, 50 }, c.Received.OfType<CombatEventMessage>().Where(e => e.Kind == SimEventKind.Damage).Select(e => e.Amount));
            });
        }

        // Seat 3 dies at once, with blue in seat 0 as its attacker.
        private static void KillRed(HostRig rig, RawClient blue)
        {
            rig.Host.World.Heroes[3].Position = new Vec2(-67_000, 2000);
            rig.Host.World.Heroes[3].Hp = 50;
            blue.Order(1, Verb.AttackTarget, target: 4);
            rig.Run(2000);
            Assert.False(rig.Host.World.Heroes[3].IsAlive);
        }

        private static void Leave(HostRig rig, RawClient client, int seat)
        {
            client.Channel.Close();
            rig.Run(100);
            Assert.False(rig.Host.TakenSeats[seat]);
        }

        [Fact]
        public void Joining_and_leaving_before_the_start_does_not_count()
        {
            var rig = new HostRig(Settings(startPlayers: 2));
            Leave(rig, rig.Seat(4), 4);
            var blue = rig.Seat(0);
            Assert.Equal(HostState.Waiting, rig.Host.State);
            rig.Seat(3);
            KillRed(rig, blue);
            Assert.Equal(MatchOutcome.BlueWins, rig.Host.Result?.Outcome);
        }

        [Fact]
        public void Joining_and_leaving_during_play_without_an_order_does_not_count()
        {
            var rig = new HostRig(Settings(startPlayers: 2));
            var blue = rig.Seat(0);
            rig.Seat(3);
            Leave(rig, rig.Seat(4), 4);
            KillRed(rig, blue);
            Assert.Equal(MatchOutcome.BlueWins, rig.Host.Result?.Outcome);
        }

        [Fact]
        public void Changing_seats_before_the_start_leaves_only_the_new_seat_in_play()
        {
            var rig = new HostRig(Settings(startPlayers: 2));
            var red = rig.Seat(5);
            red.Order(1, Verb.Stop); // Before the start no order is taken, so this does not count either.
            rig.Run(100);
            Leave(rig, red, 5);
            rig.Seat(3);
            KillRed(rig, rig.Seat(0));
            Assert.Equal(MatchOutcome.BlueWins, rig.Host.Result?.Outcome);
        }

        /// <summary>
        /// SPEC section 22: a disconnect keeps the hero in the match, and its player may take the seat back until the end.
        /// So the side has not lost while that hero lives, whether or not its player ever gave an order.
        /// </summary>
        [Fact]
        public void A_player_from_the_start_who_leaves_for_good_still_counts()
        {
            var rig = new HostRig(Settings(startPlayers: 3));
            var blue = rig.Seat(0);
            rig.Seat(3);
            Leave(rig, rig.Seat(4), 4);
            KillRed(rig, blue);
            rig.Run(2000);
            Assert.Equal(HostState.Playing, rig.Host.State);

            rig.Host.World.Heroes[4].Hp = 0;
            rig.Run(500);
            Assert.Equal((MatchOutcome.BlueWins, FinishReason.HeroDefeated), (rig.Host.Result?.Outcome, rig.Host.Result?.Reason));
        }

        [Fact]
        public void A_late_player_counts_from_the_first_order()
        {
            var rig = new HostRig(Settings(startPlayers: 2));
            var blue = rig.Seat(0);
            rig.Seat(3);
            var late = rig.Seat(4);
            late.Order(1, Verb.Hold);
            rig.Run(100);
            Leave(rig, late, 4);
            KillRed(rig, blue);
            Assert.Equal(HostState.Playing, rig.Host.State);
        }

        [Fact]
        public void A_silent_player_can_lose()
        {
            // He joined after the start and never gave an order. He is all that red has.
            var rig = new HostRig();
            var blue = rig.Seat(0);
            rig.Seat(3);
            KillRed(rig, blue);
            Assert.Equal((MatchOutcome.BlueWins, FinishReason.HeroDefeated), (rig.Host.Result?.Outcome, rig.Host.Result?.Reason));

            // A teammate who is just as silent does not keep the match going.
            rig = new HostRig();
            blue = rig.Seat(0);
            rig.Seat(3);
            rig.Seat(4);
            KillRed(rig, blue);
            Assert.Equal(MatchOutcome.BlueWins, rig.Host.Result?.Outcome);

            // One who has played does, until he dies too.
            rig = new HostRig();
            blue = rig.Seat(0);
            rig.Seat(3);
            rig.Seat(4).Order(1, Verb.Hold);
            KillRed(rig, blue);
            Assert.Equal(HostState.Playing, rig.Host.State);
            rig.Host.World.Heroes[4].Hp = 0;
            rig.Run(100);
            Assert.Equal(MatchOutcome.BlueWins, rig.Host.Result?.Outcome);
        }

        [Fact]
        public void A_seat_nobody_holds_is_a_target_and_its_death_ends_nothing()
        {
            var rig = new HostRig();
            var blue = rig.Seat(0);
            // Looked in and left.
            Leave(rig, rig.Seat(3), 3);
            KillRed(rig, blue);
            Assert.Equal(HostState.Playing, rig.Host.State);

            // Nor can a stranger end the match by sitting down on a hero that fell before he came.
            var stranger = rig.Seat(3);
            rig.Run(500);
            Assert.Equal(HostState.Playing, rig.Host.State);

            // Not with an order either, while a silent player of that team is still alive or without one.
            var silent = rig.Seat(4);
            stranger.Order(1, Verb.Hold);
            rig.Run(500);
            Assert.Equal(HostState.Playing, rig.Host.State);
            Leave(rig, silent, 4);
            stranger.Order(2, Verb.Hold);
            rig.Run(500);
            Assert.Equal(HostState.Playing, rig.Host.State);
        }

        [Fact]
        public void Time_up_abandoned_and_stopped()
        {
            var timed = new HostRig(Settings(tickLimit: 45));
            var player = timed.Seat(0);
            timed.Run(3000);
            Assert.Equal(HostState.Done, timed.Host.State);
            Assert.Equal((MatchOutcome.Draw, FinishReason.TimeLimit, 45), (player.Finish!.Outcome, player.Finish.Reason, player.Finish.Tick));
            Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(timed.Host.ToReplay(), RulesVersion.Current, MatchMaps.Crossroads).Outcome);

            var left = new HostRig(Settings(abandonTicks: 30));
            left.Seat(0).Channel.Close();
            left.Run(3000);
            Assert.Equal(HostState.Done, left.Host.State);
            Assert.Equal((MatchOutcome.Void, FinishReason.Abandoned), (left.Host.Result!.Outcome, left.Host.Result.Reason));

            var stopped = new HostRig();
            var told = stopped.Seat(0);
            stopped.Host.Stop();
            stopped.Run(500);
            Assert.Equal(HostState.Done, stopped.Host.State);
            Assert.Equal(FinishReason.ServerFault, told.Finish!.Reason);
        }

        [Fact]
        public void A_fault_in_the_rules_voids_the_match()
        {
            var world = new WorldState(1, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray());
            var rig = new HostRig(Settings(), new Simulation(world, new FaultyIntake(20), new MovementStage(), new CombatStage(), MatchMaps.Crossroads.Map));
            var player = rig.Seat(0);
            rig.Run(2000);
            Assert.Equal(HostState.Done, rig.Host.State);
            Assert.Equal((MatchOutcome.Void, FinishReason.ServerFault), (player.Finish!.Outcome, player.Finish.Reason));
            Assert.Equal(20, rig.Host.ToReplay().FinalTick);
        }

        /// <summary>The commands of the tick that crashed are not in the replay, so the log must have all of them.</summary>
        [Fact]
        public void A_fault_in_the_rules_puts_its_commands_in_the_log()
        {
            var world = new WorldState(1, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray());
            var intake = new IntakeThatCannotTakeR();
            var rig = new HostRig(Settings(), new Simulation(world, intake, new MovementStage(), new CombatStage(), MatchMaps.Crossroads.Map));
            var blue = rig.Seat(0);
            var red = rig.Seat(3);
            rig.Host.World.Heroes[3].Position = new Vec2(-67_000, 2000); // in sight, or the attack would name nobody
            blue.Order(1, Verb.Hold); // worked, so it is in the replay and not in the log
            rig.Run(100);
            blue.Send(new CommandMessage(7, new[] { new CommandIntent(2, 41, Verb.Move, 0, -1234, 5678), new CommandIntent(3, 42, Verb.AttackTarget, 4, 0, 0) }));
            red.Send(new CommandMessage(7, new[] { new CommandIntent(1, 43, Verb.CastR, 0, 900, -800) }));
            rig.Run(100);

            int tick = intake.FailedOn!.Value;
            Assert.Equal((MatchOutcome.Void, FinishReason.ServerFault), (rig.Host.Result!.Outcome, rig.Host.Result.Reason));
            Assert.Contains(rig.Log, l => l.Contains($"Tick {tick} failed") && l.Contains("planted"));
            Assert.Equal(new[]
            {
                $"command 1 of 3: arrival tick {tick}, seat 0, sequence 2, client tick 41, verb Move (1), target 0, aim -1234 5678",
                $"command 2 of 3: arrival tick {tick}, seat 0, sequence 3, client tick 42, verb AttackTarget (2), target 4, aim 0 0",
                $"command 3 of 3: arrival tick {tick}, seat 3, sequence 1, client tick 43, verb CastR (8), target 0, aim 900 -800",
            }, rig.Log.Where(l => l.StartsWith("command ")));

            // Known only once the replay is made, and not in its file. The normal rules can take R, so there it does not crash.
            Assert.DoesNotContain(rig.Log, l => l.Contains(nameof(CrashPlayback.NoCrash)));
            Assert.Equal(tick, rig.Host.ToReplay().FinalTick);
            rig.Host.ToReplay();
            Assert.Single(rig.Log, l => l.Contains($"tick {tick}") && l.Contains(nameof(CrashPlayback.NoCrash)));
        }

        [Fact]
        public void A_stall_is_caught_up_in_small_parts()
        {
            var rig = new HostRig();
            rig.Seat(0);
            int tick = rig.Host.World.Tick;
            rig.Host.Advance(rig.Now + 60_000);
            Assert.Equal(MatchHost.MaxTicksPerAdvance, rig.Host.World.Tick - tick);
            rig.Host.Advance(rig.Now + 60_001);
            Assert.InRange(rig.Host.World.Tick - tick, MatchHost.MaxTicksPerAdvance, MatchHost.MaxTicksPerAdvance + 1);
        }

        /// <summary>Builds the real release server in a folder of its own and starts it.</summary>
        [Fact]
        public void Release_has_no_open_door()
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(root!.FullName, "Relay.slnx"))) root = root.Parent;
            var temp = Directory.CreateTempSubdirectory("relay-release-");
            try
            {
                // Only the project folders that the server is made from, so the build cannot touch the ones in use.
                foreach (var file in new[] { "Directory.Build.props", "global.json" }) File.Copy(Path.Combine(root.FullName, file), Path.Combine(temp.FullName, file));
                foreach (var part in new[] { "Core", "Server", Path.Combine("Game", "Packages") }) CopySource(Path.Combine(root.FullName, part), Path.Combine(temp.FullName, part));

                var output = Path.Combine(temp.FullName, "out");
                var build = Run("build", Path.Combine(temp.FullName, "Server", "Relay.Server"), "-c", "Release", "-o", output, "--nologo", "-v", "quiet", "-p:RunAnalyzers=false");
                Assert.True(build.Code == 0, build.Text);
                Assert.False(File.Exists(Path.Combine(output, "Relay.DevNet.dll")));

                var server = Run(Path.Combine(output, "Relay.Server.dll"), "--port", "0");
                Assert.Equal(1, server.Code);
                Assert.Contains("no network", server.Text);
            }
            finally
            {
                temp.Delete(true);
            }
        }

        private static void CopySource(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var file in Directory.EnumerateFiles(from)) File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
            foreach (var folder in Directory.EnumerateDirectories(from).Where(d => Path.GetFileName(d) is not ("bin" or "obj")))
                CopySource(folder, Path.Combine(to, Path.GetFileName(folder)));
        }

        private static (int Code, string Text) Run(params string[] args)
        {
            // The test host sets MSBuild variables that would lead a build astray.
            var start = new ProcessStartInfo(DotnetPath()) { RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var name in start.Environment.Keys.Where(k => k.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)).ToList()) start.Environment.Remove(name);
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(240_000))
            {
                process.Kill(true);
                Assert.Fail($"dotnet {string.Join(' ', args)} did not end.");
            }
            // A build may leave a compiler server behind that holds on to the output. The process itself has ended, so do not wait for that.
            Task.WaitAll(new Task[] { output, error }, 10_000);
            return (process.ExitCode, string.Concat(new[] { output, error }.Select(t => t.IsCompletedSuccessfully ? t.Result : "(output not closed)")));
        }

        private static string DotnetPath()
        {
            var self = Environment.ProcessPath;
            return self != null && Path.GetFileNameWithoutExtension(self) == "dotnet" ? self : "dotnet";
        }

        private sealed class FaultyIntake : ICommandIntake
        {
            private readonly CommandIntake _real = new();
            private readonly int _tick;
            public FaultyIntake(int tick) => _tick = tick;

            public void Accept(WorldState world, IReadOnlyList<StampedCommand> arrived, TickData tick)
            {
                if (world.Tick == _tick) throw new InvalidOperationException("planted");
                _real.Accept(world, arrived, tick);
            }
        }

        private sealed class IntakeThatCannotTakeR : ICommandIntake
        {
            private readonly CommandIntake _real = new();
            public int? FailedOn { get; private set; }

            public void Accept(WorldState world, IReadOnlyList<StampedCommand> arrived, TickData tick)
            {
                if (arrived.Any(c => c.Command.Verb == Verb.CastR))
                {
                    FailedOn = world.Tick;
                    throw new InvalidOperationException("planted");
                }
                _real.Accept(world, arrived, tick);
            }
        }

        private sealed class BrokenChannel : IChannel
        {
            private readonly bool _onPoll;
            public BrokenChannel(bool onPoll) => _onPoll = onPoll;
            public ChannelState State => ChannelState.Open;
            public ChannelCloseReason CloseReason => ChannelCloseReason.None;
            public void Poll(long nowMs) { if (_onPoll) throw new InvalidOperationException("planted"); }
            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message) => throw new InvalidOperationException("planted");
            public bool TryReceive(out ChannelMessage message) => throw new InvalidOperationException("planted");
            public void Close() => throw new InvalidOperationException("planted");
            public void Dispose() => throw new InvalidOperationException("planted");
        }
    }
}
