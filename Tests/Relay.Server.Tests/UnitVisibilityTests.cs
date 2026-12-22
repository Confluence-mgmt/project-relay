using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>SPEC sections 06, 09, 21 and 38 for minions, gates, camps and gold: what a hacked game can and cannot find out.</summary>
    public class UnitVisibilityTests
    {
        private const int WestFang = 21, EastShell = 25;

        private static void Step(HostRig rig, int ticks)
        {
            for (int until = rig.Host.World.Tick + ticks; rig.Host.World.Tick < until; rig.Run(5))
                Assert.True(rig.Host.State == HostState.Playing, string.Join("\n", rig.Log));
        }

        private static string[] BytesOf(IEnumerable<RawClient> clients) => clients.SelectMany(c => c.Packets).Select(Convert.ToHexString).ToArray();

        /// <summary>
        /// The strongest form: whatever units do that a team does not see, not one byte is different. So nothing gives them away, not an id
        /// that is too high, not a number that jumps, not a timer, and not the length or the moment of a message.
        /// </summary>
        [Fact]
        public void Not_one_byte()
        {
            (string[] Blue, HostRig Rig, int Hidden) Play(bool isBusy)
            {
                var random = new RandomStream(5, "hidden units");
                var hidden = new List<int>();
                int hiddenEvents = 0;
                var units = new ScriptedUnits
                {
                    EachTick = (world, tick) =>
                    {
                        // The same in both: an enemy wave walks into sight of the gate, and blue has one of its own.
                        if (world.Tick is 40 or 100 or 160) for (int i = 0; i < 3; i++) ScriptedUnits.Spawn(world, Team.Red, -30_000 - i * 700, 26_000);
                        if (world.Tick is 60) for (int i = 0; i < 3; i++) ScriptedUnits.Spawn(world, Team.Blue, -44_000 - i * 700, 26_000);
                        for (int i = 0, known = 0; i < world.Minions.Length; i++)
                        {
                            if (hidden.Contains(world.Minions[i].Id)) continue;
                            known++;
                            world.Minions[i].Place += new Vec2(world.Minions[i].Team == Team.Red ? -60 : 40, 0);
                            if (world.Minions[i].Team == Team.Red && (world.Tick + known) % 40 == 0) tick.AddEvent(world, SimEventKind.AttackStarted, world.TakeCastId(), world.Minions[i].Id, 12);
                        }
                        if (world.Tick % 50 == 30 && world.Minions.Any(m => m.Team == Team.Red && !hidden.Contains(m.Id)))
                            ScriptedUnits.Hit(world, tick, 12, world.Minions.First(m => m.Team == Team.Red && !hidden.Contains(m.Id)).Id, 145);
                        if (!isBusy) return;

                        // And only in one of them, far away: minions come, walk, fight and die, a camp is hit, killed and comes back, and gold is earned.
                        if (world.Tick % 20 == 0) hidden.Add(ScriptedUnits.Spawn(world, Team.Red, 40_000, 10_000, UnitKind.RangedMinion));
                        for (int i = 0; i < world.Minions.Length; i++)
                            if (hidden.Contains(world.Minions[i].Id)) world.Minions[i].Place += new Vec2(random.Next(100) - 50, random.Next(100) - 50);
                        if (world.Tick % 7 == 0 && hidden.Count > 0) tick.AddEvent(world, SimEventKind.AttackStarted, world.TakeCastId(), hidden[^1], 4);
                        if (world.Tick % 60 == 10 && world.Minions.Any(m => hidden.Contains(m.Id)))
                            ScriptedUnits.Hit(world, tick, 4, world.Minions.First(m => hidden.Contains(m.Id)).Id, 1_000);
                        if (world.Camps[4].IsAlive && world.Tick % 25 == 0) ScriptedUnits.Hit(world, tick, 5, EastShell, 700);
                        foreach (var kind in new[] { MatchEventKind.CampWoke, MatchEventKind.CampGaveUp, MatchEventKind.CampGotHome, MatchEventKind.SlamStarted, MatchEventKind.SlamLanded, MatchEventKind.Healed })
                            tick.Announce(world, kind, kind == MatchEventKind.Healed ? 5 : EastShell, amount: 5);
                        tick.Announce(world, MatchEventKind.GoldEarned, 5, EastShell, 80);
                        tick.Announce(world, MatchEventKind.RankReached, 5, amount: 1);
                        tick.Announce(world, MatchEventKind.Spawned, 6, place: new Vec2(68_000, 0), team: Team.Red);
                        hiddenEvents += tick.Events.Count;
                    },
                };
                var rig = ScriptedUnits.Rig(units);
                // Blue stands where the wave comes, red is far off.
                for (int seat = 0; seat < 3; seat++) rig.Host.World.Heroes[seat].Position = new Vec2(-52_000 + 1_500 * seat, 26_000);
                rig.Host.World.Heroes[4].Position = new Vec2(41_500, 0); // next to the camp it robs
                var clients = Enumerable.Range(0, 6).Select(seat => rig.Seated(seat, acknowledges: seat != 1)).ToList();
                Step(rig, 60);
                // A hacked game tries every number: those of hidden minions and camps, and of nobody.
                for (int turn = 1; turn <= 40; turn++)
                {
                    clients[0].Order(turn, Verb.AttackTarget, target: turn % 3 == 0 ? EastShell : turn % 3 == 1 ? 103 + turn : 4 + turn % 3);
                    Step(rig, 15);
                }
                Assert.All(clients, c => Assert.False(c.IsClosed));
                return (BytesOf(clients.Take(3)), rig, hiddenEvents);
            }

            var quiet = Play(false);
            var busy = Play(true);
            Assert.True(quiet.Blue.Length > 3 * 300, $"{quiet.Blue.Length}");
            Assert.Equal(quiet.Blue, busy.Blue);
            // It proves something only if there was much to see on both sides.
            Assert.True(busy.Hidden > 100, $"{busy.Hidden}");
            Assert.Equal(CampMode.Away, busy.Rig.Host.World.Camps[4].State.Mode);
            var view = busy.Rig.Clients[0].Views[^1].Match!;
            Assert.Contains(busy.Rig.Clients[0].Views, v => v.Match!.Units.Count(u => u.Team == Team.Red && EntityIds.IsMinion(u.Id)) >= 3);
            Assert.Contains(busy.Rig.Clients[0].Views, v => v.Match!.Units.Any(u => EntityIds.IsMinion(u.Id) && u.Hp == 0));
            Assert.Contains(busy.Rig.Clients[0].Views, v => v.Match!.Units.Any(u => u.Attack != null));
            // In the match there were many more than blue has numbers for.
            Assert.InRange(view.Units.Max(u => u.Id), 101, 112);
            Assert.True(busy.Rig.Host.World.Minions.Max(m => m.Id) > 130);
            Assert.Contains(busy.Rig.Clients[4].Views, v => v.Match!.Find(EastShell) is { Hp: 0 });
        }

        /// <summary>Everything a snapshot says about units, against the truth and the rules of sight, for both teams on every snapshot.</summary>
        [Fact]
        public void Units_are_shown_to_who_sees_them()
        {
            var random = new RandomStream(8, "walkers");
            var truth = new Dictionary<int, (UnitInfo[] Units, bool[] Blue, bool[] Red)>();
            var units = new ScriptedUnits
            {
                EachTick = (world, tick) =>
                {
                    if (world.Tick % 30 == 0) ScriptedUnits.Spawn(world, (Team)(world.Tick / 30 % 2), random.Next(60_000) - 30_000, random.Next(40_000) - 20_000);
                    for (int i = 0; i < world.Minions.Length; i++)
                    {
                        Vec2 to = world.Minions[i].Place + new Vec2(random.Next(400) - 200, random.Next(400) - 200);
                        if (Crossroads.Contains(to)) world.Minions[i].Place = to;
                    }
                    if (world.Tick % 11 == 0 && world.Minions.Length > 8) ScriptedUnits.Hit(world, tick, 11, world.Minions[random.Next(world.Minions.Length)].Id, 200);
                },
                AtTheEnd = (world, tick) =>
                {
                    var all = Enumerable.Range(0, world.UnitCount).Select(world.UnitAt).Where(u => !u.IsHero && (u.IsStructure || u.Hp > 0)).ToArray();
                    bool[] By(Team team) => all.Select(u => TeamSight.Sees(world, tick.Sight, team, u)).ToArray();
                    truth[world.Tick] = (all, By(Team.Blue), By(Team.Red));
                },
            };
            var rig = ScriptedUnits.Rig(units, players: 2);
            var clients = new[] { rig.Seated(0, acknowledges: true), rig.Seated(3, acknowledges: true) };
            for (int seat = 0; seat < 6; seat++) rig.Host.World.Heroes[seat].Position = new Vec2(-25_000 + 10_000 * seat, 3_000 * (seat % 3));
            Step(rig, 1_500);

            int hidden = 0, seen = 0;
            foreach (var client in clients)
            {
                var team = client == clients[0] ? Team.Blue : Team.Red;
                foreach (var view in client.Views.Where(v => v.Tick > 0))
                {
                    var (all, blue, red) = truth[view.Tick - 1];
                    var mine = (team == Team.Blue ? blue : red).Zip(all).Where(u => u.First).Select(u => u.Second).ToArray();
                    // A minion that sees and dies on this tick has still seen, so there can be a few more for one snapshot.
                    var shown = view.Match!.Units.Where(u => EntityIds.IsStructure(u.Id) || u.Hp > 0).ToArray();
                    var expected = mine.Select(u => (u.Kind, u.Team, Rounded(u.Place), u.Hp)).ToList();
                    foreach (var unit in shown) if (!expected.Remove((unit.Kind, unit.Team, unit.Position, unit.Hp))) hidden++;
                    Assert.Empty(expected);
                    seen += shown.Length;
                }
                Assert.InRange(client.Views[^1].Match!.Units.Max(u => u.Id), 101, 100 + truth[truth.Count - 1].Units.Length + 60);
            }
            Assert.True(seen > 10_000, $"{seen}");
            Assert.InRange(hidden, 0, seen / 200);
        }

        private static Vec2 Rounded(Vec2 place) => new UnitSnapshot(101, UnitKind.MeleeMinion, Team.Blue, place, Direction.From(new Vec2(1, 0)), 1).Position;

        /// <summary>SPEC section 09: a team knows when a camp returns once it has seen it die. Whoever finds it empty learns only that.</summary>
        [Fact]
        public void Timers_are_what_the_team_saw()
        {
            Action<WorldState, TickData>? script = null;
            var units = new ScriptedUnits { EachTick = (world, tick) => script?.Invoke(world, tick) };
            var rig = ScriptedUnits.Rig(units, players: 2);
            var blue = rig.Seated(0, acknowledges: true);
            var red = rig.Seated(3, acknowledges: true);
            var world = rig.Host.World;
            CampTimerSnapshot Timer(RawClient client) => client.Views[^1].Match!.Timers.Single(t => t.CampId == WestFang);

            // The first time is a rule of the game, so both know it.
            Step(rig, 20);
            Assert.All(new[] { blue, red }, c => Assert.All(c.Views[^1].Match!.Timers, t => Assert.Equal((CampTimerKind.Returns, CampNumbers.FirstSpawnTick), (t.Kind, t.ReturnTick))));
            Step(rig, CampNumbers.FirstSpawnTick);
            Assert.Equal((CampTimerKind.Standing, CampTimerKind.Standing), (Timer(blue).Kind, Timer(red).Kind));
            Assert.Null(blue.Views[^1].Match!.Find(WestFang));

            // Red steals it. Blue goes on thinking that it stands there.
            world.Heroes[3].Position = CrossroadsMap.Camps[0].Home + new Vec2(1_500, 0);
            Step(rig, 4);
            Assert.Equal((CampKind.Fang, CampMode.Calm, 1_800, null), (red.Views[^1].Match!.Find(WestFang)!.Value.Camp, red.Views[^1].Match!.Find(WestFang)!.Value.Mode, red.Views[^1].Match!.Find(WestFang)!.Value.Hp, red.Views[^1].Match!.Find(WestFang)!.Value.Team));
            int died = -1;
            script = (w, tick) =>
            {
                if (died >= 0) return;
                died = w.Tick;
                ScriptedUnits.Hit(w, tick, 4, WestFang, 5_000);
            };
            Step(rig, 30);
            Assert.Equal((CampTimerKind.Returns, died + CampNumbers.RespawnTicks), (Timer(red).Kind, Timer(red).ReturnTick));
            Assert.Equal((CampTimerKind.Standing, 0), (Timer(blue).Kind, Timer(blue).ReturnTick));
            // Red saw it fall, for half a second. Then nothing is left of it.
            Assert.Contains(red.Views, v => v.Match!.Find(WestFang) is { Hp: 0, Mode: CampMode.Away });
            Assert.Null(red.Views[^1].Match!.Find(WestFang));
            Assert.All(blue.Views, v => Assert.Null(v.Match!.Find(WestFang)));
            Assert.DoesNotContain(blue.Received.OfType<CombatEventMessage>(), e => e.TargetId == WestFang);
            Assert.Contains(red.Received.OfType<CombatEventMessage>(), e => e is { TargetId: WestFang, Kind: SimEventKind.Damage, Flags: SimEventFlags.Lethal });

            // Blue looks and finds nothing. It does not hear when it was, and red does not hear that blue looked.
            world.Heroes[0].Position = CrossroadsMap.Camps[0].Home + new Vec2(-1_500, 0);
            Step(rig, 10);
            Assert.Equal((CampTimerKind.Unknown, 0), (Timer(blue).Kind, Timer(blue).ReturnTick));
            Assert.Equal(CampTimerKind.Returns, Timer(red).Kind);
        }

        /// <summary>Every gate is on everybody's map with its HP, because the HUD shows it (SPEC section 16). What it aims at is not, when it is hidden.</summary>
        [Fact]
        public void A_gate_does_not_name_a_hidden_target()
        {
            int hiddenHero = 5;
            var units = new ScriptedUnits { EachTick = (world, tick) => { if (world.Tick % 30 == 10) tick.AddEvent(world, SimEventKind.AttackStarted, world.TakeCastId(), 15, hiddenHero); } };
            var rig = ScriptedUnits.Rig(units, players: 2);
            var blue = rig.Seated(0, acknowledges: false);
            var red = rig.Seated(3, acknowledges: false);
            Step(rig, 200);
            Assert.Contains(red.Views, v => v.Match!.Find(15)!.Value.Attack is { TargetId: 5 });
            Assert.Contains(blue.Views, v => v.Match!.Find(15)!.Value.Attack is { TargetId: EntityIds.None });
            Assert.All(blue.Views, v => Assert.NotEqual(5, v.Match!.Find(15)!.Value.Attack?.TargetId));
            foreach (var view in red.Views.Where(v => v.Match!.Find(15)!.Value.Attack != null)) Assert.Equal(6, view.Match!.Find(15)!.Value.Attack!.Value.LandTick % 30 - 10);
        }

        /// <summary>A match without a field stays what it was.</summary>
        [Fact]
        public void A_duel_has_no_units()
        {
            var rig = new HostRig();
            var player = rig.Seated(0, acknowledges: true);
            rig.Run(1_000);
            Assert.All(player.Views, v => Assert.Null(v.Match));
        }
    }
}
