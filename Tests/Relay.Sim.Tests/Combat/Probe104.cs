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

        [Fact] public void P11_Wall2()
        {
            foreach (var verb in new[] { Verb.Move, Verb.AttackMove }) foreach (bool wall in new[] { false, true }) foreach (bool foe in new[] { false, true })
            {
                var b = Open(); if (foe) b.Place(3, 6_000, 0); var way = Direction.From(new Vec2(-1, 0)); if (wall) b.World.SetRamparts(new[] { new Rampart(Team.Red, 4, 15, new Vec2(3_000, 0), way, 6_000, 500, 0, 300) }); b.Send(0, verb, x: 12_000); int first = 0, side = 0, end = 0; for (int t = 1; t < 600 && end == 0; t++) { b.Until(t); Heal(b); side = Math.Max(side, Math.Abs(b.World.Heroes[0].Position.Y)); if (first == 0 && Blows(b) > 0) first = t; if (b.World.Heroes[0].Order == OrderKind.None) end = t; }
                o.WriteLine($"{verb}, wall {wall} (stands {b.World.Ramparts.Count()}), enemy {foe}: first blow {first}, most aside {side} mm, arrived {end}");
            }
        }
        [Fact] public void P12_BesideTheWallHeRunsRound() // enemy 1.2 m behind a long wall that stays
        {
            var b = Open(); b.Place(3, 4_500, 0); b.World.SetRamparts(new[] { new Rampart(Team.Red, 4, 15, new Vec2(3_000, 0), Direction.From(new Vec2(-1, 0)), 14_000, 500, 0, 2_000) }); b.Send(0, Verb.AttackMove, x: 1_500, y: 12_000); var trail = new List<string>(); int turns = 0, last = 0, end = 0; for (int t = 1; t < 900 && end == 0; t++) { b.Until(t); Heal(b); var h = b.World.Heroes[0]; if (h.OrderTargetId != last) { turns++; last = h.OrderTargetId; } if (t % 40 == 0) trail.Add(h.Position.ToString() + (h.OrderTargetId != 0 ? "*" : "")); if (h.Order == OrderKind.None) end = t; } o.WriteLine($"turns {turns}, blows {Blows(b)}, arrived {end}: {string.Join(" ", trail.Take(14))}");
        }
        [Fact] public void P13_SpamInAFight() // three enemies walk about at random, he clicks among them
        {
            foreach (int every in new[] { 900, 6, 3 }) { int landed = 0, cancelled = 0; for (int seed = 0; seed < 10; seed++) { var r = new Random(seed); var b = Open().Place(3, 2_000, 0).Place(4, 2_500, 1_200).Place(5, 2_500, -1_200); for (int t = 0; t < 300; t++) { for (int s = 3; s < 6; s++) if (t % 12 == s) b.Send(s, Verb.Move, x: 2_000 + r.Next(-900, 900), y: r.Next(-1_300, 1_300)); if (t % every == 0) b.Send(0, Verb.AttackMove, x: 2_200, y: 0); b.Until(t + 1); Heal(b); } landed += b.Hits.Count(h => h.Target >= 4 && h.Amount > 0); cancelled += b.Events.Count(e => e.Kind == SimEventKind.AttackCancelled && e.SourceId == 1); } o.WriteLine($"click among three every {every} ticks: {landed / 10.0} blows landed in 10 s, {cancelled / 10.0} cancelled"); }
        }
    }
}
