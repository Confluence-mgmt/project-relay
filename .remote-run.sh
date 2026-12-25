set -e
rm -f Tests/Relay.Sim.Tests/Bots/React.cs Tests/Relay.Tools.Tests/Match/RevPeople.cs Tests/Relay.Sim.Tests/Bots/RevTests.cs
python3 - <<'P'
p='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotSmith.cs'; s=open(p).read()
a='            // Three or four rams end a match, one or two do not.\n'
assert a in s
s=s.replace(a,'            if (FixSide == (scene.Me.Id - 1) / 3 && CoreInDanger(scene)) return Wants.Smith;\n'+a)
s=s.replace('        private const int Party = 2,','''#pragma warning disable CS0649
        [ThreadStatic] internal static int FixSide1;
#pragma warning restore CS0649
        internal static int FixSide => FixSide1 - 1;
        private static bool CoreInDanger(BotScene scene)
        {
            if (TeamPlan.Count(scene.View, own: true) == 2) return false;
            foreach (var st in scene.View.Structures)
            {
                if (!st.IsOwn || st.Kind != UnitKind.Core) continue;
                int w = scene.CountMinions(false, st.Place, JungleBot.ThreatMm);
                foreach (var foe in scene.Foes) if (Ranges.InRange(st.Place, foe.Place, JungleBot.ThreatMm)) w += 3;
                return w >= 3;
            }
            return false;
        }
        private const int Party = 2,''')
s=s.replace('internal sealed class SmithMode','public sealed class SmithMode').replace('internal static int FixSide1','public static int FixSide1')
open(p,'w').write(s)
P
cat > Tests/Relay.Sim.Tests/Bots/RevAb.cs <<'C'
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Bots
{
    public class RevAb
    {
        readonly ITestOutputHelper _o; public RevAb(ITestOutputHelper o) => _o = o;
        static readonly HeroDef[] Usual = { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero };
        static readonly HeroDef[] Three = { JinwooKit.Hero, JinwooKit.Hero, JinwooKit.Hero };
        [Fact] public void Core()
        {
            foreach (var skill in new[] { BotSkill.Regular, BotSkill.Strong }) foreach (int fix in new[] { 0, 1 }) foreach (var h in new[] { Usual, Three })
            {
                int won = 0, lost = 0, draw = 0, falls = 0, away = 0; string eg = ""; var low = new List<string>();
                int n = 100;
                Parallel.For(0, n, i =>
                {
                    int side = i % 2; SmithMode.FixSide1 = fix == 1 ? side + 1 : 0; ulong seed = (ulong)(881_000 + i / 2);
                    var world = new WorldState(seed, h.Concat(h).ToArray()); var sim = new Simulation(world, TestField.Map);
                    var bots = new MatchBots(TestField.Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), skill, seed, $"{((s / 3 == side) ? "a" : "b")}{s % 3}")).ToArray());
                    var last = new int[6]; var lh = new int[6]; var dead = new int[6]; var deaths = new int[6]; var st = new int[6];
                    while (!world.IsOver)
                    {
                        var o = bots.Think(world);
                        foreach (var b in bots.Bots) { if (b.Mode is SmithMode && world.Heroes[b.Seat].IsAlive) { last[b.Seat] = world.Tick; st[b.Seat]++; } if (!world.Heroes[b.Seat].IsAlive) dead[b.Seat]++; }
                        foreach (var d in sim.Step(o).Deaths)
                        {
                            if (LaneNumbers.IsMinion(d.Kind) && EntityIds.IsHero(d.KillerId)) lh[d.KillerId - 1]++;
                            if (d.Kind == UnitKind.Hero) deaths[d.VictimId - 1]++;
                            if (d.Kind == UnitKind.Core) lock (_o) { falls++; int t = (int)d.Team!.Value; int k = Enumerable.Range(t * 3, 3).Count(s => last[s] > 0 && world.Tick - last[s] < 150 && world.Heroes[s].IsAlive); if (k > 0) { away++; if (eg == "") eg = $"seed {seed} side {side} tick {world.Tick} {k} of them at the Smith"; } }
                        }
                    }
                    lock (_o)
                    {
                        var w = world.Status == MatchStatus.BlueWins ? 0 : world.Status == MatchStatus.RedWins ? 1 : -1; if (w == side) won++; else if (w < 0) draw++; else lost++;
                        foreach (int s in new[] { 0, 2, 3, 5 }) if (fix == 0 && lh[s] / (world.Tick / 1800.0) < 2) low.Add($"{seed}/{s}: {lh[s]} in {world.Tick / 1800.0:0.0} min, deaths {deaths[s]}, dead {dead[s] / 30} s, smith {st[s] / 30} s");
                    }
                });
                _o.WriteLine($"AB {skill} {(h == Usual ? "jbk" : "jjj")} {(fix == 1 ? "side a saves its core first" : "as in the PR")}: a won {won} lost {lost} draw {draw}; cores fallen {falls}, with a living bot of the loser in SmithMode in the last 5 s {away} {eg}");
                foreach (var l in low.Take(8)) _o.WriteLine("   LOW " + l);
            }
        }
    }
}
C
dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~RevAb" --logger "console;verbosity=detailed" 2>&1 | grep "AB \|LOW\|error\|Passed\|Failed"
