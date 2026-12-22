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
        [Fact] public void J_jam()
        {
            var e = new M(Team.Blue).Far().Hero(3, -49000, 25600);
            while (e.W.Tick < 4000) { if (e.W.Tick < 2500 && e.W.Tick % 90 == 0) e.Send(3, Verb.Move, -49000, e.W.Tick / 90 % 2 == 0 ? 25600 : 26400); if (e.W.Tick == 2500) e.Send(3, Verb.Move, 0, 0); e.Step(); }
            foreach (var q in e.W.Minions.Where(q => q.Id < 160 && q.Lane == SmithLane.Upper)) _o.WriteLine($"XX jam {q.Id} {q.Place} side {q.Path.Side} detour {q.Path.Detour} wait {q.Path.WaitEndTick - e.W.Tick} face {q.Facing.X},{q.Facing.Y}");
            // Mortal divers of ordinary length: an enemy (or two) comes to the blue gate for a few seconds and leaves; he is healed only while away.
            for (int mode = 0; mode < 3; mode++)
            {
                int jams = 0, jammed = 0, dives = 0, dead = 0; string first = "";
                for (int seed = 0; seed < 60; seed++)
                {
                    var r = new Random(1000 * mode + seed); var m = new M().Far(); foreach (var h in m.W.Heroes) h.ImmuneEndTick = 0; m.Hero(3, -30000, 15000, false); m.Hero(4, -30000, 16500, false); if (mode == 2) m.Hero(0, -50000, 21000, false);
                    var seen = new HashSet<int>(); int until = 0; bool near = false;
                    while (m.W.Tick < 6000)
                    {
                        if (m.W.Tick >= until) { near = !near && m.W.Tick < 4600; until = m.W.Tick + (near ? r.Next(90, 300) : r.Next(200, 700)); if (near) dives++; }
                        if (m.W.Tick % 20 == 0) for (int s = 3; s < (mode == 0 ? 4 : 5); s++)
                        {
                            var h = m.W.Heroes[s]; if (!h.IsAlive) continue;
                            if (near) { int k = r.Next(6); int x = -46000 + r.Next(-4500, 4500), y = 26000 + r.Next(-4500, 4000); m.Send(s, k == 0 ? Verb.CastE : k == 1 ? Verb.CastQ : Verb.Move, x, y); }
                            else { m.Send(s, Verb.Move, -28000, 14000 + 1000 * (s - 3)); if (h.Position.X > -36000) h.Hp = h.MaxHp; }
                        }
                        if (mode == 2 && m.W.Tick % 25 == 0) m.Send(0, r.Next(5) == 0 ? Verb.CastQ : Verb.Move, -46000 + r.Next(-4000, 4000), 26000 + r.Next(-4500, 4000));
                        m.Step();
                    }
                    dead += m.W.Heroes.Count(h => !h.IsAlive);
                    var held = m.W.Minions.Where(q => q.Team == Team.Blue && !m.Pass.ContainsKey(q.Id) && m.W.Tick - m.Born[q.Id] > 1200).ToArray();
                    if (held.Length > 0) { jams++; jammed += held.Length; if (first == "") first = $"seed {seed}: " + string.Join(" ", held.Select(q => $"{q.Id}:{q.Place}s{q.Path.Side}")); }
                }
                _o.WriteLine($"XX dive mode {mode}: 60 matches, {dives} dives, dead heroes {dead}, matches with a jam {jams}, minions held {jammed}. {first}");
            }
        }
    }
}
EOF
dotnet test Tests/Relay.Sim.Tests --nologo -p:TreatWarningsAsErrors=false --filter "FullyQualifiedName~Rev." --logger "console;verbosity=detailed" > /tmp/o.txt 2>&1; grep -E "XX|error|Passed|Failed|^ *(Assert|Tick|[0-9]+ [0-9]+ )" /tmp/o.txt | cut -c1-700

echo "--- variant: whoever finds no room on either side of its way takes the other side of the gate from then on"
python3 - <<'EOP'
p='Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Lanes/LaneMarch.cs';t=open(p).read()
a='path.WaitEndTick = now + WaitTicks;';assert a in t
open(p,'w').write(t.replace(a,'{ path.WaitEndTick = now + WaitTicks; path.Side = path.Side < 0 ? 1 : -1; }'))
EOP
dotnet test Tests/Relay.Sim.Tests --nologo -p:TreatWarningsAsErrors=false --filter "FullyQualifiedName~Rev.|FullyQualifiedName~LanesAlive|FullyQualifiedName~LaneRules" --logger "console;verbosity=detailed" > /tmp/o.txt 2>&1; grep -E "XX|error|^ *(Passed|Failed)" /tmp/o.txt | cut -c1-500
