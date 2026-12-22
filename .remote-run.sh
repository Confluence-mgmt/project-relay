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
        [Fact] public void A_mirror()
        {
            var m = new M(); int bad = 0, ahead = 0, waves = 0; var order = new Dictionary<int, (int t, UnitKind k)>();
            while (m.W.Tick < 27001) { m.Step(); if (!Mir(m, m, false)) bad++; foreach (var q in m.W.Minions) if (m.Pass.ContainsKey(q.Id)) order.TryAdd(q.Id, (m.W.Tick, q.Kind)); }
            foreach (var g in order.Where(k => k.Key < 101 + 460).GroupBy(k => (k.Key - 101) / 5)) { waves++; if (g.Where(e => e.Value.k == UnitKind.RangedMinion).Min(e => e.Value.t) < g.Where(e => e.Value.k == UnitKind.MeleeMinion).Max(e => e.Value.t)) ahead++; }
            _o.WriteLine($"XX mirror errors {bad}, waves {waves}, ranged ahead {ahead}, {m.Report(26000)}, left {m.W.Minions.Length}");
        }
        [Fact] public void B_undefended()
        {
            foreach (var t in new[] { Team.Blue, Team.Red }) { var m = new M(t).Far(); string log = ""; int f = 0; while (m.W.Tick < 12000 && m.W.Structures.All(s => s.Kind != UnitKind.Core || s.IsAlive)) { m.Step(); if (f != m.W.FallenGates) { f = m.W.FallenGates; log += $" {f}@{m.W.Tick}"; } } _o.WriteLine($"XX undefended {t}{log} core@{m.W.Tick} {m.Report(5000)}"); }
        }
        [Fact] public void C_afk()
        {
            foreach (var (x, y) in new[] { (-46000, 29000), (-48000, 28500), (-43500, 23750), (-46000, 23000) })
            { var m = new M().Far().Hero(0, x, y); while (m.W.Tick < 12000 && m.W.Structures.All(s => s.Kind != UnitKind.Core || s.IsAlive)) m.Step(); _o.WriteLine($"XX afk {x},{y} t{m.W.Tick} hp {string.Join(",", m.W.Structures.Select(s => s.State.Hp))} blue/red upper {m.W.Minions.Count(q => q.Team == Team.Blue && q.Lane == SmithLane.Upper)}/{m.W.Minions.Count(q => q.Team == Team.Red && q.Lane == SmithLane.Upper)} {m.Report(11000)}"); }
        }
        [Fact] public void D_sweep()
        {
            int n = 0, held = 0, worst = 0;
            foreach (var team in new[] { Team.Blue, Team.Red }) foreach (int up in new[] { 1, -1 }) for (int x = -51000; x <= -41000; x += 400) for (int y = 21600; y <= 30000; y += 400)
            {
                int sx = team == Team.Blue ? x : -x; if (!Full.Value.GridOf(500, 0).Fits(new Vec2(sx, up * y))) continue;
                var m = new M(team).Far().Hero(team == Team.Blue ? 0 : 3, sx, up * y); while (m.W.Tick < 1300) m.Step(); n++;
                int miss = m.Born.Count(b => !m.Pass.ContainsKey(b.Key)); int slow = m.Pass.Values.Max(); worst = Math.Max(worst, slow);
                if (miss > 0 || slow > 330) { held++; _o.WriteLine($"XX sweep {team} {sx},{up * y} missing {miss} slowest {slow}"); }
            }
            _o.WriteLine($"XX sweep {n} places, slow or held {held}, worst {worst}");
        }
        [Fact] public void E_in_and_out()
        {
            // a friend, or an enemy nobody can hurt, walks between places at a fixed rhythm for three waves, then leaves
            var routes = new[] { new[] { (-46000, 29000), (-41000, 27000) }, new[] { (-46000, 29000), (-46000, 22900) }, new[] { (-48300, 28300), (-49500, 26000) }, new[] { (-46000, 22900), (-46000, 20500) }, new[] { (-49000, 25600), (-49000, 26400) }, new[] { (-46000, 22900), (-46000, 21900) } };
            foreach (int seat in new[] { 0, 3 }) foreach (int up in new[] { 1, -1 }) for (int r = 0; r < routes.Length; r++) foreach (bool jump in new[] { false, true }) 
            {
                string line = "";
                foreach (int beat in new[] { 5, 15, 30, 60, 90, 150 })
                {
                    var m = new M(Team.Blue).Far().Hero(seat, routes[r][0].Item1, up * routes[r][0].Item2);
                    while (m.W.Tick < 3600) { if (m.W.Tick < 2500 && m.W.Tick % beat == 0) { var p = routes[r][m.W.Tick / beat % 2]; if (jump) m.W.Heroes[seat].Position = new Vec2(p.Item1, up * p.Item2); else m.Send(seat, Verb.Move, p.Item1, up * p.Item2); } if (m.W.Tick == 2500) m.Send(seat, Verb.Move, 0, 0); m.Step(); }
                    line += $" | {beat}: {m.Report(3000)}";
                }
                _o.WriteLine($"XX {(seat == 0 ? "friend" : "enemy")} up{up} route{r} {(jump ? "jumps" : "walks")}{line}");
            }
        }
        [Fact] public void F_two_and_three()
        {
            foreach (var pts in new[] { new[] { (-46000, 29000), (-46000, 23000) }, new[] { (-46000, 29000), (-43500, 23750) }, new[] { (-48500, 27800), (-48500, 24200) } }) foreach (int leave in new[] { 1000, 99999 })
            { var m = new M(Team.Blue).Far(); for (int i = 0; i < pts.Length; i++) m.Hero(i, pts[i].Item1, pts[i].Item2); while (m.W.Tick < 3000) { if (m.W.Tick == leave) m.Send(1, Verb.Move, 0, 0); m.Step(); } _o.WriteLine($"XX two {string.Join(" ", pts)} second leaves {leave}: {m.Report(2300)}"); }
        }
        [Fact] public void G_swapped()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var a = new M(); var b = new M(); var r = new Random(seed); int bad = -1;
                foreach (var m in new[] { a, b }) foreach (var h in m.W.Heroes) h.ImmuneEndTick = seed % 2 == 0 ? 1000000 : 0;
                while (a.W.Tick < 5000 && bad < 0)
                {
                    for (int s = 0; s < 6; s++) if (r.Next(20) == 0)
                    { int x = (r.Next(4) == 0 ? 1 : -1) * (s < 3 ? 1 : -1) * r.Next(41000, 51000), y = (r.Next(2) == 0 ? 1 : -1) * r.Next(21500, 30000); var v = r.Next(8) switch { 0 => Verb.CastE, 1 => Verb.CastR, 2 => Verb.CastQ, _ => Verb.Move }; a.Send(s, v, x, y); b.Send((s + 3) % 6, v, -x, y); }
                    a.Step(); b.Step(); if (!Mir(a, b, true)) bad = a.W.Tick;
                }
                _o.WriteLine($"XX swapped seed {seed} first difference {bad} at {a.W.Tick} {a.Report(4000)}");
            }
        }
    }
}
EOF
dotnet test Tests/Relay.Sim.Tests --nologo -p:TreatWarningsAsErrors=false --filter "FullyQualifiedName~Rev." --logger "console;verbosity=detailed" > /tmp/o.txt 2>&1; grep -E "XX|error|Passed|Failed|^ *(Assert|Tick|[0-9]+ [0-9]+ )" /tmp/o.txt | cut -c1-700
rm Tests/Relay.Sim.Tests/Lanes/Rev.cs
cat > /tmp/mut.py <<'EOF'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Lanes/'
G,M,L=S+'LaneGround.cs',S+'LaneMarch.cs',S+'LaneStage.cs'
muts=[('none',M,'',''),
('never turns side',M,'if (IsPlugged(structure, me.Place, behind, hand) &&','if (false && IsPlugged(structure, me.Place, behind, hand) &&'),
('turns even if both plugged',M,' && !IsPlugged(structure, me.Place, behind, -hand)',''),
('chaser ignores plug',M,'if (IsPlugged(structure, me.Place, goal, hand) &&','if (false && IsPlugged(structure, me.Place, goal, hand) &&'),
('side not kept',M,'                        TurnSide(ref me);\n',''),
('plug on whole circle',M,'if (isBetween) return true;','return true;'),
('odd one never changes',L,'world.LanesMemory.Waves % 2','0'),
('front half outer',L,'lane == SmithLane.Lower','lane == SmithLane.Upper'),
('offset 2.35',M,'AroundMm = 750','AroundMm = 350'),
('gate shots blockable',L,'me.Place, canBeBlocked: numbers.CanBeBlocked','me.Place, canBeBlocked: true'),
('structures never help',L,'if (structure.IsAlive && structure.Team == victim.Team)','if (false)'),
('shield calls no help',L,'hurt.Kind != SimEventKind.Damage && hurt.Kind != SimEventKind.ShieldDamaged','hurt.Kind != SimEventKind.Damage'),
('always seen',L,'isSeen: !matters || TeamSight','isSeen: true || TeamSight'),
('toSource negated',L,'me.Place - target.Place','target.Place - me.Place'),
('no cancel on stop',L,'tick.AddEvent(world, SimEventKind.AttackCancelled, castId, me.Id, aimedAt);\n                    break;','break;'),
('no cancel on retarget',L,'if (aimedAt != EntityIds.None) tick.AddEvent','if (false) tick.AddEvent'),
('shot cast id 0',L,'world.FireFollowingShot(me.Id, me.Team, castId','world.FireFollowingShot(me.Id, me.Team, 0'),
('Keep does nothing',G,'if (Allows(field, road, wanted)) return wanted;','return wanted;'),
('push cap 3000',M,'MostPushMm = 300','MostPushMm = 3000'),
('same spot both west',M,'me == Team.Blue ? -1 : 1, 0','-1, 0'),
('chaser takes own side',M,'if (side != 0) hand','if (false) hand')]
for n,f,a,b in muts:
    o=open(f).read()
    if a and a not in o: print('NOMATCH',n,flush=True); continue
    open(f,'w').write(o.replace(a,b,1) if a else o)
    r=subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--nologo','-p:TreatWarningsAsErrors=false','--filter','FullyQualifiedName~LanesAliveTests|FullyQualifiedName~LaneRulesTests'],capture_output=True,text=True)
    out=r.stdout+r.stderr
    print('BUILDERROR' if 'error CS' in out else 'CAUGHT' if r.returncode else 'SURVIVED',n,sorted(set(re.findall(r'^\s*Failed .*?Tests\.(\w+)',out,re.M))),flush=True)
    open(f,'w').write(o)
EOF
python3 /tmp/mut.py
