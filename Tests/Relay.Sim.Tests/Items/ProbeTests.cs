using System.Reflection;
using Relay.Sim.Tests.Match;
using Relay.Sim.Tests.World;
using Relay.Sim.Tests.Bots;
using Xunit.Abstractions;
using static Relay.Sim.ItemId;
namespace Relay.Sim.Tests.Items
{
    public class ProbeTests
    {
        private readonly ITestOutputHelper _o;
        public ProbeTests(ITestOutputHelper o) => _o = o;
        static void Gold(WorldState w, int seat, int g) => typeof(EconomyState).GetMethod("AddGold", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(w.EconomyMemory, new object[] { seat, g });

        [Fact]
        public void P1_use_then_undo()
        {
            Vec2 home = TestField.Crossroads.Fountain(Team.Blue);
            foreach (var (verb, target) in new[] { (Verb.AttackTarget, 5), (Verb.CastQ, 0), (Verb.CastE, 0), (Verb.CastR, 0) })
            foreach (bool buys in new[] { false, true })
            {
                var kits = Enumerable.Repeat(JinwooKit.Hero, 6).ToArray();
                var s = new Simulation(new WorldState(4, kits), new StageSet { Lanes = new IdleStages(), Camps = new IdleStages(), Smith = new IdleStages() }, TestField.Map);
                var w = s.World; int n = 0;
                w.Heroes[0].RaiseTo(6);
                w.Heroes[4].RaiseTo(9);
                Gold(w, 0, 20000);
                w.Heroes[0].Position = home + new Vec2(3_000, 0); w.Heroes[4].Position = home + new Vec2(4_600, 0);
                s.Step(new[] { new StampedCommand(w.Tick, new Command(0, ++n, 0, verb, target, 1, 0)) });
                int dealt = 0; bool bought = false, undone = false; 
                for (int i = 0; i < 60; i++)
                {
                    var c = new List<StampedCommand>();
                    if (buys && !bought && i == 1) { bought = true; c.Add(new StampedCommand(w.Tick, new Command(0, ++n, 0, Verb.Buy, (int)Grudgebearer, 0, 0))); }
                    if (buys && dealt > 0 && !undone) { undone = true; c.Add(new StampedCommand(w.Tick, new Command(0, ++n, 0, Verb.UndoTrade, 0, 0, 0))); }
                    var t = s.Step(c);
                    if (t.ShopRefusals.Count > 0) _o.WriteLine($"   refused {t.ShopRefusals[0].Reason}");
                    dealt += t.Events.Where(e => e.SourceId == 1 && e.TargetId == 5 && e.Kind == SimEventKind.Damage).Sum(e => e.Amount);
                }
                _o.WriteLine($"{verb} buys {buys}: dealt {dealt}, spent after {w.Heroes[0].Bag.SpentGold}");
            }
        }

        [Fact]
        public void P2_random()
        {
            int trades = 0, refused = 0, orders = 0, usedUndo = 0; var kinds = new Dictionary<string, int>();
            for (int seed = 0; seed < 12; seed++)
            {
                var r = new Random(seed);
                var kits = new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero, JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero };
                var named = new NamedMap("test-full", TestField.Map);
                var s = new Simulation((ulong)seed, kits, TestField.Map); var w = s.World;
                var n = new int[6]; var late = new List<StampedCommand>();
                var model = Enumerable.Range(0, 6).Select(_ => new HeroBag()).ToArray();
                var used = new bool[6]; // since the last trade
                for (int tick = 0; tick < 3000; tick++)
                {
                    foreach (var h in w.Heroes)
                    {
                        if (r.Next(150) == 0) Gold(w, h.Seat, r.Next(900));
                        if (r.Next(120) == 0) h.Position = r.Next(3) > 0 ? TestField.Crossroads.Fountain(h.Team) + new Vec2(r.Next(-3000, 3000), r.Next(-2500, 2500)) : new Vec2(r.Next(-3000, 3000), 0);
                        if (h.IsAlive && r.Next(400) == 0) h.Hp = 1;
                    }
                    var c = new List<StampedCommand>();
                    for (int seat = 0; seat < 6; seat++)
                        for (int k = r.Next(40) == 0 ? 120 : r.Next(3); k > 0; k--)
                        {
                            var v = r.Next(3) > 0 ? (Verb)r.Next(13, 17) : (Verb)r.Next(1, 10);
                            int target = v == Verb.Buy ? r.Next(0, 27) : v == Verb.Sell ? r.Next(-1, 7) : v == Verb.AttackTarget ? r.Next(1, 7) : r.Next(2);
                            var cmd = new StampedCommand(w.Tick, new Command(seat, ++n[seat], r.Next(tick + 1), v, target, r.Next(-5000, 5000), r.Next(-5000, 5000)));
                            if (r.Next(20) == 0) late.Add(cmd); else c.Add(cmd);
                            if (r.Next(10) == 0) c.Add(cmd);
                        }
                    if (r.Next(10) == 0) { foreach (var l in late) c.Add(new StampedCommand(w.Tick, l.Command)); late.Clear(); }
                    orders += c.Count;
                    var hp = w.Heroes.Select(h => (h.Hp, h.MaxHp, h.HighestMaxHp, h.IsAlive, h.Bag.SpentGold, h.Bag.UndoCount)).ToArray();
                    var t = s.Step(c);
                    refused += t.ShopRefusals.Count;
                    Assert.True(t.ShopRefusals.Select(x => (x.Seat, x.Sequence)).Distinct().Count() == t.ShopRefusals.Count);
                    foreach (var h in w.Heroes)
                    {
                        int pocket = h.Bag.PocketGold(w.EconomyMemory.GoldOf(h.Seat));
                        Assert.True(pocket >= 0 && h.Bag.SpentGold >= 0, $"{seed} {tick} {h.Seat} {pocket} {h.Bag.SpentGold}");
                        int worth = h.Bag.Slots.Where(i => i != None).Sum(i => ItemTable.Of(i).Price);
                        Assert.True(worth <= h.Bag.SpentGold, $"items {worth} spent {h.Bag.SpentGold}"); // never more than was paid
                        var fresh = h.Def.Stats!.At(h.Level); var all = new List<StatStack>(); h.Bag.AddStats(all); var sheet = new StatSheet(h.Def.Stats!, h.Level, all);
                        foreach (StatKind k in Enum.GetValues(typeof(StatKind))) Assert.Equal(sheet[k], h.Sheet![k]);
                        Assert.InRange(h.Hp, 0, h.MaxHp);
                        Assert.InRange(h.HighestMaxHp, h.MaxHp, 100000);
                        if (h.Bag.SpentGold != hp[h.Seat].SpentGold) trades++;
                        if (!HeroBag.IsOpen(h.IsAlive, h.Position, TestField.Crossroads.Fountain(h.Team))) Assert.Equal(0, h.Bag.UndoCount);
                        bool acts = t.Events.Any(e => e.SourceId == h.EntityId && (e.Kind == SimEventKind.Damage || e.Kind == SimEventKind.CastReleased));
                        if (acts && h.Bag.UndoCount > 0) { usedUndo++; foreach (var e in t.Events.Where(e => e.SourceId == h.EntityId)) kinds[$"{e.Kind} alive={h.IsAlive}"] = kinds.GetValueOrDefault($"{e.Kind} alive={h.IsAlive}") + 1; }
                    }
                    if (tick % 100 == 0) Assert.Equal(TestWorlds.Checksum(w), TestWorlds.Checksum(w.Clone()));
                }
            }
            _o.WriteLine($"orders {orders}, trades {trades}, refused {refused}, acted with undo left {usedUndo}: {string.Join(", ", kinds)}");
        }

        [Fact]
        public void P3_every_next_can_be_bought()
        {
            foreach (var hero in new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero })
                for (int seed = 0; seed < 400; seed++)
                {
                    var r = new Random(seed); var bag = new HeroBag(); int earned = 0;
                    for (int i = 0; i < 60; i++)
                    {
                        earned += r.Next(400);
                        if (r.Next(4) == 0) bag.Buy((ItemId)r.Next(1, 25), earned, true);
                        if (r.Next(12) == 0) bag.Sell(r.Next(6), true);
                        if (ShopAdvice.NextFor(hero.Stats!, bag, earned, seed % 2 == 0) is NextPurchase next && next.Price <= bag.PocketGold(earned))
                        {
                            var why = bag.Clone().Buy(next.Item, earned, true);
                            Assert.True(why == ShopRefusal.None, $"{why} {next.Item} for {next.Goal} with {string.Join(",", bag.Slots)}");
                        }
                    }
                }
        }

        [Fact]
        public void P4_bots()
        {
            if (Environment.GetEnvironmentVariable("PROBE_BOTS") == null) return;
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong })
            {
                var lines = new System.Collections.Concurrent.ConcurrentBag<string>();
                Parallel.For(0, 24, seed =>
                {
                    var kits = new[] { BraumKit.Hero, JinwooKit.Hero, KiteKit.Hero }; if (seed % 2 == 1) kits = new[] { KiteKit.Hero, BraumKit.Hero, JinwooKit.Hero };
                    var s = new Simulation((ulong)(700 + seed), kits.Concat(kits).ToArray(), TestField.Map); var w = s.World;
                    var b = new MatchBots(TestField.Map, Enumerable.Range(0, 6).Select(x => new BotPlayer(x, MatchBots.RoleOf(x), skill, (ulong)seed, $"bot {x}")).ToArray());
                    var home = new int[6]; var longest = new int[6]; int refused = 0, trips = 0; var was = new Vec2[6]; var still = new int[6]; var longStill = new int[6]; var out1 = new bool[6];
                    var homeAll = new int[6]; var left = new int[6];
                    while (w.Tick < 28000 && w.Status <= MatchStatus.Overtime)
                    {
                        var t = s.Step(b.Think(w)); refused += t.ShopRefusals.Count;
                        foreach (var h in w.Heroes)
                        {
                            bool at = h.IsAlive && HeroBag.IsOpen(true, h.Position, TestField.Crossroads.Fountain(h.Team));
                            if (w.Tick < 600) at = false;
                            if (at) { home[h.Seat]++; homeAll[h.Seat]++; if (out1[h.Seat]) trips++; out1[h.Seat] = false; } else { home[h.Seat] = 0; if (h.IsAlive) out1[h.Seat] = true; }
                            longest[h.Seat] = Math.Max(longest[h.Seat], home[h.Seat]);
                            still[h.Seat] = h.IsAlive && h.Position == was[h.Seat] && !h.Windup.HasValue && !h.Cast.HasValue && !h.RecallStartTick.HasValue && h.Order != OrderKind.Attack && w.Tick > 900 ? still[h.Seat] + 1 : 0;
                            longStill[h.Seat] = Math.Max(longStill[h.Seat], still[h.Seat]); was[h.Seat] = h.Position;
                        }
                    }
                    lines.Add($"{skill} {seed} ticks {w.Tick} refused {refused} trips {trips} longest at home {longest.Max()} still {longStill.Max()} pocket at end {string.Join("/", w.Heroes.Select(h => h.Bag.PocketGold(w.EconomyMemory.GoldOf(h.Seat))))}");
                });
                foreach (var l in lines.OrderBy(x => x)) _o.WriteLine(l);
            }
        }
    }
}
