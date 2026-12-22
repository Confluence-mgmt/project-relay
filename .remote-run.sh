export DOTNET_NOLOGO=1
sed -i 's#<ProjectReference Include="../../Core/Relay.Sim/Relay.Sim.csproj" />#&<ProjectReference Include="../../Core/Relay.Content/Relay.Content.csproj" />#' Tests/Relay.Sim.Tests/Relay.Sim.Tests.csproj
cat > Tests/Relay.Sim.Tests/Lanes/Rev.cs <<'EOF'
using Relay.Sim;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Lanes
{
    public class Rev
    {
        readonly ITestOutputHelper _o; public Rev(ITestOutputHelper o) => _o = o;
        static readonly Lazy<MatchMap> Full = new(() => { var m = Relay.Content.MatchMaps.FullCrossroads.Map; m.MakeAll(); return m; });
        sealed class Stage : ILaneStage
        {
            public Team? Only; readonly LaneStage _l = new();
            public void SpawnWaves(WorldState w, TickData t) { _l.SpawnWaves(w, t); if (Only is Team o) typeof(WorldState).GetProperty("Minions")!.SetValue(w, w.Minions.Where(m => m.Team == o).ToArray()); }
            public void Act(WorldState w, TickData t) => _l.Act(w, t);
            public void AfterHits(WorldState w, TickData t) => _l.AfterHits(w, t);
        }
        sealed class M
        {
            public Simulation S; public WorldState W => S.World; int _q; readonly List<StampedCommand> _n = new(); public int Outside;
            public Dictionary<int, int> Born = new(), Pass = new(); public Dictionary<int, int> Flips = new(), Last = new();
            public M(Team? only = null) { var idle = new IdleStages(); S = new Simulation(TestWorlds.New(), new StageSet { Lanes = new Stage { Only = only }, Camps = idle, Economy = idle, Ending = idle }, Full.Value); }
            public void Send(int seat, Verb v, int x, int y, int target = 0) => _n.Add(new StampedCommand(W.Tick, new Command(seat, ++_q, 0, v, target, x, y)));
            public M Far() { for (int i = 0; i < 6; i++) Hero(i, 0, i < 3 ? 1000 * i : -1000 * i + 500); return this; }
            public M Hero(int seat, int x, int y, bool immune = true) { W.Heroes[seat].Position = new Vec2(x, y); if (immune) W.Heroes[seat].ImmuneEndTick = 1000000; return this; }
            public void Step()
            {
                S.Step(_n.ToArray()); _n.Clear(); var g = Full.Value.GridOf(350, W.FallenGates);
                foreach (var m in W.Minions)
                {
                    if (!g.Fits(m.Place)) Assert.Fail($"{W.Tick} {m.Id} wall"); if ((m.Place - m.StartPlace).Length > 434) Assert.Fail($"{W.Tick} {m.Id} jump");
                    Born.TryAdd(m.Id, W.Tick); if ((m.Team == Team.Blue ? m.Place.X : -m.Place.X) > -41000) Pass.TryAdd(m.Id, W.Tick - Born[m.Id]);
                    if (Last.TryGetValue(m.Id, out int s) && s != m.Path.Side) Flips[m.Id] = Flips.GetValueOrDefault(m.Id) + 1; Last[m.Id] = m.Path.Side;
                }
            }
            public string Report(int endBorn) { var b = Born.Where(k => k.Value <= endBorn).ToArray(); var ok = b.Where(k => Pass.ContainsKey(k.Key)).ToArray(); return $"passed {ok.Length}/{b.Length} slowest {(ok.Length == 0 ? 0 : ok.Max(k => Pass[k.Key]))} most turns {(Flips.Count == 0 ? 0 : Flips.Values.Max())}"; }
        }
        static bool Mir(M a, M b, bool swap)
        {
            foreach (var l in new[] { SmithLane.Upper, SmithLane.Lower }) foreach (var t in new[] { Team.Blue, Team.Red })
            {
                var p = a.W.Minions.Where(m => m.Lane == l && m.Team == t).ToArray(); var q = b.W.Minions.Where(m => m.Lane == l && m.Team != t).ToArray();
                if (p.Length != q.Length) return false;
                for (int i = 0; i < p.Length; i++) if (p[i].Place != new Vec2(-q[i].Place.X, q[i].Place.Y) || p[i].State.Hp != q[i].State.Hp || p[i].Path.Side != q[i].Path.Side) return false;
            }
            return !swap || Enumerable.Range(0, 6).All(s => a.W.Heroes[s].Position == new Vec2(-b.W.Heroes[(s + 3) % 6].Position.X, b.W.Heroes[(s + 3) % 6].Position.Y) && a.W.Heroes[s].Hp == b.W.Heroes[(s + 3) % 6].Hp);
        }
        [Fact] public void H_detail()
        {
            foreach (int beat in new[] { 45, 50, 55, 60, 70, 80, 90, 110, 130 })
            {
                var m = new M().Far().Hero(0, -46000, 29000); int most = 0;
                while (m.W.Tick < 6000) { if (m.W.Tick < 4500 && m.W.Tick % beat == 0) m.Send(0, Verb.Move, -46000, m.W.Tick / beat % 2 == 0 ? 29000 : 22900); if (m.W.Tick == 4500) m.Send(0, Verb.Move, -60000, 6000); m.Step(); most = Math.Max(most, m.Born.Count(b => m.W.Tick - b.Value > 330 && !m.Pass.ContainsKey(b.Key))); }
                _o.WriteLine($"XX pacing {beat}: {m.Report(5000)}, over 330 ticks {m.Pass.Count(p => p.Value > 330)}, most held at once {most}, blue gates {m.W.Structures[1].State.Hp} red {m.W.Structures[4].State.Hp}");
            }
            var e = new M(Team.Blue).Far().Hero(3, -49000, 25600);
            while (e.W.Tick < 7000)
            {
                if (e.W.Tick < 2500 && e.W.Tick % 90 == 0) e.Send(3, Verb.Move, -49000, e.W.Tick / 90 % 2 == 0 ? 25600 : 26400); if (e.W.Tick == 2500) e.Send(3, Verb.Move, 0, 0); e.Step();
                if (e.W.Tick >= 2500 && e.W.Tick % 250 == 0) _o.WriteLine($"XX enemy t{e.W.Tick} hero {e.W.Heroes[3].Position} order {e.W.Heroes[3].Order} unpassed {string.Join(" ", e.W.Minions.Where(q => q.Lane == SmithLane.Upper && !e.Pass.ContainsKey(q.Id)).Take(6).Select(q => q.Id + ":" + q.Place))}");
            }
        }
    }
}
EOF
dotnet test Tests/Relay.Sim.Tests --nologo -p:TreatWarningsAsErrors=false --filter "FullyQualifiedName~Rev." --logger "console;verbosity=detailed" > /tmp/o.txt 2>&1; grep -E "XX|error|Passed|Failed|^ *(Assert|Tick|[0-9]+ [0-9]+ )" /tmp/o.txt | cut -c1-700
