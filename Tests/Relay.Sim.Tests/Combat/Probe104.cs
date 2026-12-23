using Relay.Sim;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Combat
{
    public class Probe104(ITestOutputHelper o)
    {
        static UnitBattle Far(UnitBattle b) { for (int s = 0; s < 6; s++) b.Place(s, (s < 3 ? -1 : 1) * (55_000 + 1_500 * (s % 3)), -10_000); return b.Place(0, 0, 0); }
        static UnitBattle Open() => Far(new UnitBattle());
        static int Blows(UnitBattle b, int by = 1) => b.Events.Count(e => e.Kind == SimEventKind.AttackStarted && e.SourceId == by);
        static void Heal(UnitBattle b) { foreach (var h in b.World.Heroes) h.Hp = h.MaxHp; }

        [Fact] public void P01_Walls()
        {
            var r = new Random(7); var grid = RealMap.Grid; int runs = 0, hang = 0, baseline = 0, fought = 0, arrived = 0; var shown = new List<string>();
            while (runs < 700)
            {
                Vec2 At(Vec2 c, int d) => new(c.X + r.Next(-d, d + 1), c.Y + r.Next(-d, d + 1));
                var from = At(new Vec2(0, 0), 32_000); var to = At(from, 14_000); var foe = At(new Vec2((from.X + to.X) / 2, (from.Y + to.Y) / 2), 6_000);
                if (!grid.Fits(from) || !grid.Fits(to) || !grid.Fits(foe) || (to - from).Length < 6_000 || Math.Abs(from.X) > 30_000 || Math.Abs(to.X) > 30_000) continue;
                runs++;
                (bool, int, UnitBattle) Go(Verb v, bool withFoe)
                {
                    var b = new UnitBattle(RealMap.Map); for (int s = 0; s < 6; s++) b.World.Heroes[s].Position = new Vec2((s < 3 ? -1 : 1) * (62_000 + 1_300 * (s % 3)), (s < 3 ? 3_500 : -3_500)); b.World.Heroes[0].Position = from; if (withFoe) b.World.Heroes[3].Position = foe; b.Send(0, v, x: to.X, y: to.Y);
                    for (int t = 1; t < 900; t++) { b.Until(t); Heal(b); if (Blows(b) > 0) return (true, t, b); if (b.World.Heroes[0].Order == OrderKind.None) return (true, -t, b); }
                    return (false, 0, b);
                }
                var (done, how, battle) = Go(Verb.AttackMove, true);
                if (done) { if (how > 0) fought++; else arrived++; continue; }
                hang++; if (!Go(Verb.Move, true).Item1) { baseline++; continue; }
                var trail = new List<string>(); for (int k = 0; k < 6; k++) { battle.Until(battle.World.Tick + 20); trail.Add($"{battle.World.Heroes[0].Position}{(battle.World.Heroes[0].OrderTargetId != 0 ? "*" : "")}"); }
                if (shown.Count < 6) shown.Add($"from {from} to {to}, enemy stands at {foe}: {string.Join(" ", trail)}");
            }
            o.WriteLine($"{runs} runs: fought {fought}, arrived {arrived}, neither within 30 s {hang}, of those also with a plain walk {baseline}"); foreach (var s in shown) o.WriteLine(s);
        }

        [Fact] public void P02_PickWhileHeld()
        {
            foreach (string how in new[] { "free", "stunned", "during R" })
            {
                var b = Open().Place(3, 9_000, 0); b.World.Heroes[4].Position = new Vec2(3_500, 500); 
                if (how == "stunned") b.World.Heroes[0].Statuses = new[] { new Status(StatusKind.Stun, 5, 0, 10) };
                if (how == "during R") b.Send(0, Verb.CastR, x: -1_000).Until(3);
                b.Send(0, Verb.AttackMove, x: 9_000, y: 0).Until(b.World.Tick + 200); var s = b.Events.Where(e => e.Kind == SimEventKind.AttackStarted && e.SourceId == 1).Select(e => e.TargetId).FirstOrDefault();
                o.WriteLine($"{how}: clicked on hero 4 (another one, 5, is nearer on the way). First blow on {s}");
            }
        }

        [Fact] public void P03_PickedOneWalksAway()
        {
            foreach (int off in new[] { 0, 1_900 }) { var b = Open().Place(3, 6_000, 0).Send(3, Verb.Move, x: 6_000, y: 28_000); b.Send(0, Verb.AttackMove, x: 6_000, y: -off); b.Until(300); o.WriteLine($"click {off} mm beside him: hero is at {b.World.Heroes[0].Position}, order {b.World.Heroes[0].Order}, target {b.World.Heroes[0].OrderTargetId}, click was at 6000,{-off}"); b.Until(900); o.WriteLine($"   later at {b.World.Heroes[0].Position} {b.World.Heroes[0].Order}"); }
            { var b = Open().Place(3, 6_000, 2_500).Send(3, Verb.Move, x: 6_000, y: 28_000); b.Send(0, Verb.AttackMove, x: 12_000, y: 0); int most = 0; for (int t = 1; t < 700; t++) { b.Until(t); most = Math.Max(most, b.World.Heroes[0].Position.Y); } o.WriteLine($"not picked, he walks away: hero went {most} mm aside, now {b.World.Heroes[0].Position} {b.World.Heroes[0].Order}"); }
            { var b = Open().Place(3, 38_000, 22_000).Place(0, 34_000, 20_000); b.Send(0, Verb.AttackMove, x: 38_000, y: 21_000).Until(5); b.Send(3, Verb.Move, x: 47_000, y: 26_000).Until(260); var g = b.World.Structures.First(s => b.World.TryFind(s.EntityId, out var u) && u.Id == TestField.RedUpperGate); o.WriteLine($"picked one walks behind his gate at {g.Place}: hero at {b.World.Heroes[0].Position}, {(b.World.Heroes[0].Position - g.Place).Length} mm from the gate, target {b.World.Heroes[0].OrderTargetId}"); }
        }

        [Fact] public void P04_TwoAtTheClick()
        {
            foreach (int every in new[] { 1000, 10, 5, 3, 1 }) { var b = Open(); for (int t = 0; t < 300; t++) { int s = t / 4 % 2 == 0 ? 0 : 400; b.Place(3, 1_500, 700 + s).Place(4, 1_500, -1_100 + s); if (t % every == 0) b.Send(0, Verb.AttackMove, x: 1_500, y: 0); b.Until(t + 1); Heal(b); } o.WriteLine($"two enemies sway beside the click, a click every {every} ticks: blows begun {Blows(b)}, cancelled {b.Events.Count(e => e.Kind == SimEventKind.AttackCancelled)}, landed {b.Hits.Count(h => h.Target is 4 or 5)}"); }
        }

        [Fact] public void P05_UnseenMinions()
        {
            foreach (string what in new[] { "no minion", "a minion in the brush", "a minion on open ground" })
            {
                var b = new UnitBattle(RealMap.Map); for (int s = 0; s < 6; s++) b.World.Heroes[s].Position = new Vec2((s < 3 ? -1 : 1) * (62_000 + 1_300 * (s % 3)), (s < 3 ? 3_500 : -3_500));
                b.Place(0, -15_000, 14_200).Place(3, -15_000, 15_700); int id = what == "no minion" ? 0 : b.Minion(Team.Red, what.Contains("brush") ? -15_000 : -12_000, what.Contains("brush") ? 19_000 : 15_700);
                b.Send(0, Verb.HitBack, 1).Until(90); bool seen = id != 0 && b.World.TryFind(id, out var u) && TeamSight.Sees(b.World, new Sight(RealMap.Map.Sight), Team.Blue, u); o.WriteLine($"{what} (seen: {seen}): {Blows(b)} idle blows on the hero");
            }
        }

        [Fact] public void P06_Pace()
        {
            int Count(Action<UnitBattle, int> press, int foeX = 1_500) { var b = Open().Place(3, foeX, 0); for (int t = 0; t < 900; t++) { press(b, t); b.Until(t + 1); Heal(b); } return b.Hits.Count(h => h.Target == 4 && h.Amount > 0); }
            void A(UnitBattle b, bool march) { if (march) b.Send(0, Verb.AttackMove, x: 1_500); else b.Send(0, Verb.AttackTarget, 4); }
            foreach (bool m in new[] { false, true })
            {
                var all = new List<string>(); foreach (int every in new[] { 900, 10, 3, 2, 1 }) all.Add($"every {every}: {Count((b, t) => { if (t % every == 0) A(b, m); })}");
                foreach (int gap in new[] { 2, 3, 5, 6, 7, 8, 10, 15, 29, 30, 31 }) all.Add($"with a step after {gap}: {Count((b, t) => { int k = t % 30; if (k == 0) A(b, m); else if (k == gap) b.Send(0, Verb.Move, x: 200 * (t / 30 % 2)); })}");
                foreach (int p in new[] { 4, 7, 9 }) all.Add($"press and stop in turns of {p}: {Count((b, t) => { if (t % p == 0) A(b, m); else if (t % p == p - 1) b.Send(0, Verb.Stop); })}");
                o.WriteLine((m ? "attack-move  " : "right click  ") + string.Join(", ", all));
            }
            o.WriteLine($"idle: {Count((b, t) => { if (t == 0) b.Send(0, Verb.HitBack, 1); })}, idle with small steps every 10: {Count((b, t) => { if (t == 0) b.Send(0, Verb.HitBack, 1); else if (t % 10 == 0) b.Send(0, Verb.Move, x: t / 10 % 2 * 100); })}, hold every tick {Count((b, t) => b.Send(0, Verb.Hold))}, hold once {Count((b, t) => { if (t == 0) b.Send(0, Verb.Hold); })}");
        }

        [Fact] public void P07_Dancer() // he stays just around the range at which he is taken and let go
        {
            foreach (int side in new[] { 0, 1 }) { var b = Open(); b.Place(3, 8_000, side == 0 ? 3_900 : 100).Send(0, Verb.AttackMove, x: 20_000); int arrived = 0; int turns = 0; int last = 0; for (int t = 1; t < 1800 && arrived == 0; t++) { var h = b.World.Heroes[0]; var foe = b.World.Heroes[3]; if (h.OrderTargetId != last) { turns++; last = h.OrderTargetId; } long far = (foe.Position - h.Position).Length; if (h.OrderTargetId == 4 && far < 4_900) b.Send(3, Verb.Move, x: side == 0 ? foe.Position.X : foe.Position.X + 3_000, y: side == 0 ? 20_000 : 0); else b.Send(3, Verb.Move, x: h.Position.X + 1_000, y: side == 0 ? 3_800 : 0); b.Until(t); Heal(b); if (h.Order == OrderKind.None) arrived = t; } o.WriteLine($"dancer {(side == 0 ? "beside" : "ahead")}: arrived on {arrived} (a plain walk needs about 110), {turns} changes, blows {Blows(b)}, at {b.World.Heroes[0].Position}"); }
        }

        [Fact] public void P08_StopReallyEnds()
        {
            string Try(string name, Action<UnitBattle> after) { var b = Open().Place(3, 1_500, 0).Send(0, Verb.HitBack, 1).Until(20); b.Send(0, Verb.Stop).Until(21); int n = Blows(b); after(b); b.Until(b.World.Tick + 150); return $"{name}: {Blows(b) - n} blows"; }
            o.WriteLine(string.Join("; ", Try("stop", b => { }), Try("then hit by him", b => b.Units.At(30, t => t.Hits.Add(new PendingHit(99, 4, 1, 5)))), Try("then W", b => b.Send(0, Verb.CastW, x: 1)), Try("then a recall that is broken", b => { b.Send(0, Verb.Recall).Until(30); b.Units.At(30, t => t.Hits.Add(new PendingHit(99, 4, 1, 5))); }), Try("then the setting again", b => b.Send(0, Verb.HitBack, 1)), Try("then stunned", b => b.World.Heroes[0].Statuses = new[] { new Status(StatusKind.Stun, 5, 0, 40) })));
            var c = Open().Place(3, 1_500, 0).Send(0, Verb.Stop).Until(3).Send(0, Verb.HitBack, 1).Until(90); o.WriteLine($"stop first, and then the setting for the first time: {Blows(c)} blows");
            var d = Open().Place(3, 1_500, 0).Send(0, Verb.AttackMove, x: 9_000).Until(3).Send(0, Verb.Stop).Until(100); o.WriteLine($"attack-move, stop: {Blows(d)} begun, {d.Hits.Length} landed, order {d.World.Heroes[0].Order}, march {d.World.Heroes[0].March.HasValue}");
        }

        [Fact] public void P09_DiesInTheWindup()
        {
            var b = Open().Place(3, 1_500, 0).Place(4, 1_500, 1_000); b.Send(0, Verb.AttackMove, x: 9_000).Until(3); b.World.Heroes[3].Hp = 0; b.Until(500); Heal(b); o.WriteLine(string.Join(" ", b.Events.Where(e => e.SourceId == 1).Take(8).Select(e => $"{e.Tick}:{e.Kind}:{e.TargetId}")) + $" ends {b.World.Heroes[0].Position} {b.World.Heroes[0].Order}");
        }

        [Fact] public void P10_Ramparts() // Braum's wall in the way
        {
            var b = Open().Place(3, 6_000, 0); var way = Direction.From(new Vec2(1, 0)); b.World.SetRamparts(new[] { new Rampart(Team.Red, 4, 15, new Vec2(3_500, 0), way, 5_000, 500, 0, 150) }); b.Send(0, Verb.AttackMove, x: 12_000); int first = 0; for (int t = 1; t < 400 && first == 0; t++) { b.Until(t); if (Blows(b) > 0) first = t; } o.WriteLine($"a wall of 5 m for 150 ticks between them: first blow on tick {first}, at {b.World.Heroes[0].Position}");
        }
    }
}
