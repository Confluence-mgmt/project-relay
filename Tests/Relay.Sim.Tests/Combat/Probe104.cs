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

        [Fact] public void P14_BraumsWall()
        {
            foreach (var verb in new[] { Verb.Move, Verb.AttackMove }) foreach (bool wall in new[] { false, true }) foreach (int foeX in new[] { 0, 4_300, 6_000 }) foreach (int start in new[] { 1_500, -2_000 })
            {
                var b = Far(new UnitBattle(hero: BraumKit.Practice)).Place(3, 6_500, 0).Place(0, start, 100); if (wall) b.Send(3, Verb.CastR, x: -3_500); b.Until(20); int up = b.World.Ramparts.Count(); if (foeX > 0) b.Place(3, foeX, 0); else b.Place(3, 55_000, -10_000); b.Send(0, verb, x: 12_000); int first = 0, side = 0, end = 0, turns = 0, last = 0; long stood = 0; for (int t = 21; t < 500 && end == 0; t++) { var was = b.World.Heroes[0].Position; b.Until(t); Heal(b); var h = b.World.Heroes[0]; side = Math.Max(side, Math.Abs(h.Position.Y)); if (first == 0 && Blows(b) > 0) first = t; if (first == 0 && h.Position == was) stood++; if (h.OrderTargetId != last) { turns++; last = h.OrderTargetId; } if (h.Order == OrderKind.None) end = t; }
                o.WriteLine($"{verb}, wall {up}, from {start}, enemy at {foeX}: first blow {first}, stood still {stood} ticks before it, target changes {turns}, most aside {side} mm, arrived {end}");
            }
        }
    }
}
