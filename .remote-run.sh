cat > Tests/Relay.Sim.Tests/Camps/ReviewDrive.cs <<'EOFX'
using Relay.Sim;
using Relay.Sim.Tests.Movement;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Camps
{
    public class ReviewDrive
    {
        private readonly ITestOutputHelper _o;
        public ReviewDrive(ITestOutputHelper o) => _o = o;
        static readonly (string, HeroDef)[] Heroes = { ("Jinwoo", JinwooKit.Hero), ("Braum", BraumKit.Hero), ("Kite", KiteKit.Hero) };

        [Fact] public void R_map()
        {
            var m = new CampMatch();
            foreach (int id in new[] { CampMatch.Fang, CampMatch.Shell, CampMatch.Ember })
            {
                Vec2 h = m.Of(id).State.Home; int bad = 0, all = 0, line = 0;
                for (int x = -4000; x <= 4000; x += 125) for (int y = -4000; y <= 4000; y += 125)
                {
                    if (x * x + y * y > 16_000_000) continue; all++;
                    var p = new Vec2(h.X + x, h.Y + y);
                    if (!m.CanStand(p)) { bad++; continue; }
                    for (int k = 1; k < 80; k++) if (!m.CanStand(new Vec2(h.X + x * k / 80, h.Y + y * k / 80))) { line++; break; }
                }
                _o.WriteLine($"REV map camp {id}: {all} points in ring, {bad} blocked, {line} without a straight way");
            }
        }

        // radius: where he waits between shots. dodge: leaves reach on a tell. circle: moves round camp's home.
        static bool Drive(CampMatch m, int id, int radius, bool dodge, bool circle, bool q, int sign, bool block)
        {
            var hero = m[1]; var camp = m.Of(id); var st = camp.State; Vec2 h = st.Home;
            if (!camp.IsAlive) return false;
            if (hero.Windup.HasValue || hero.Cast is ActiveCast c && c.Slot != AbilitySlot.Q) return true;
            bool archer = hero.Def.Basic.ProjectileSpeedMmPerSec > 0;
            Vec2 to = camp.Place - hero.Position;
            bool Ready(AbilitySlot s) { var a = hero.Abilities[(int)s]; return a.Charges > 0 || a.NextChargeTick <= m.Tick; }
            if (block && hero.Cast == null && st.Tell is CampTell b && Ready(AbilitySlot.W))
            {
                int eta = b.LandTick + (st.Kind == CampKind.Ember ? Math.Max(0, (int)to.Length - 600) / 400 : 0) - m.Tick;
                if (eta <= 3 && (st.Kind == CampKind.Ember || to.Length <= CampNumbers.Of(st.Kind).LandMm)) { m.Order(1, Verb.CastW, x: to.X, y: to.Y); return true; }
                if (eta <= 12) return true;
            }
            if (dodge && st.Tell is CampTell t && st.Kind != CampKind.Ember)
            {
                int land = CampNumbers.Of(st.Kind).LandMm + 50, d = (int)(hero.Position - t.Place).Length;
                int need = (land - d) * 30 / hero.Def.SpeedMmPerSec + 2;
                if (d < land)
                {
                    if (t.LandTick - m.Tick <= need)
                    {
                        // the direction that leaves its reach and stays in the ring
                        Vec2 best = default; double score = -1;
                        for (int a = 0; a < 48; a++)
                        {
                            double r = a * Math.PI / 24; var p = new Vec2(t.Place.X + (int)(land * Math.Cos(r)), t.Place.Y + (int)(land * Math.Sin(r)));
                            if (!st.IsInRing(p) || !m.CanStand(p)) continue;
                            double s = 1e6 - (p - hero.Position).Length; if (s > score) { score = s; best = p; }
                        }
                        if (score > 0) m.Walk(1, best.X, best.Y);
                        return true;
                    }
                }
                else if (!archer) return true;
            }
            int range = hero.BasicRangeMm(m.Tick) + 0;
            if (q && Ready(AbilitySlot.Q) && hero.Cast == null && st.IsInRing(hero.Position) && to.Length <= (archer ? 6000 : 2800)) { m.Order(1, Verb.CastQ, x: to.X, y: to.Y); return true; }
            if (m.Tick + 1 < hero.AttackReadyTick && circle && hero.Cast == null)
            {
                Vec2 centre = archer ? h : camp.Place;
                Vec2 o = hero.Position - centre; double ang = Math.Atan2(o.Y, o.X) + sign * (archer ? 0.5 : 1.0);
                m.Walk(1, centre.X + (int)(radius * Math.Cos(ang)), centre.Y + (int)(radius * Math.Sin(ang)));
                return true;
            }
            if (hero.OrderTargetId != id) m.Attack(1, id);
            return true;
        }

        [Fact] public void R_each_camp()
        {
            foreach (var (name, def) in Heroes)
                foreach (int id in new[] { CampMatch.Fang, CampMatch.Shell, CampMatch.Ember })
                {
                    var res = new List<(int lost, double s, string p)>();
                    bool archer = def.Basic.ProjectileSpeedMmPerSec > 0;
                    foreach (int radius in archer ? new[] { 3000, 3500, 3800, 3950 } : new[] { 1500, 1900 })
                    foreach (bool dodge in new[] { false, true }) foreach (bool circle in new[] { false, true })
                    foreach (bool q in new[] { true, false }) foreach (int sign in new[] { 1, -1 }) foreach (bool block in new[] { false, true })
                    {
                        var m = new CampMatch(def); Vec2 h = m.Of(id).State.Home;
                        m.Place(1, h.X - (archer ? radius : 1900), h.Y).Until(301);
                        while (m.Tick < 2400 && m.Deaths.All(d => d.VictimId != id) && m[1].Hp > 0) { Drive(m, id, radius, dodge, circle, q, sign, block); m.Step(); }
                        int lost = m.Events.Where(e => e.TargetId == 2 && e.Kind == SimEventKind.Damage).Sum(e => e.Amount);
                        bool ok = m.Deaths.Any(d => d.VictimId == id);
                        res.Add((ok ? lost : 9999, (m.Tick - 301) / 30.0, $"r{radius} dodge{dodge} circle{circle} q{q} sign{sign} block{block} resets{m.Told(id).Count(t => t.Kind == MatchEventKind.CampGaveUp)}"));
                    }
                    foreach (var r in res.OrderBy(x => x.lost).ThenBy(x => x.s).Take(4)) _o.WriteLine($"REV {name} camp {id}: lost {r.lost} of {def.MaxHp} in {r.s:0.0} s, {r.p}");
                    var still = res.First(x => x.p.Contains("dodgeFalse circleFalse qTrue") && x.p.Contains("blockFalse"));
                    _o.WriteLine($"REV {name} camp {id}: stands: lost {still.lost} in {still.s:0.0}");
                    _o.WriteLine($"REV {name} camp {id}: did not finish {res.Count(x => x.lost == 9999)} of {res.Count}");
                }
        }

        [Fact] public void R_round()
        {
            foreach (var (name, def) in Heroes) foreach (int mode in new[] { 0, 1, 2, 3 })
            {
                bool move = (mode & 1) != 0, block = (mode & 2) != 0, archer = def.Basic.ProjectileSpeedMmPerSec > 0;
                var m = new CampMatch(def); m.Place(0, -68_000, 2_000).Place(1, -68_000, 0).Place(2, -68_000, -2_000);
                string log = "";
                foreach (int id in new[] { CampMatch.Fang, CampMatch.Shell, CampMatch.Ember })
                {
                    Vec2 h = m.Of(id).State.Home; m.Walk(1, h.X - (archer ? 3500 : 1900), h.Y);
                    while (m.Tick < 5000 && m[1].Hp > 0 && m.Deaths.All(d => d.VictimId != id)) { Drive(m, id, archer ? 3800 : 1700, move, move, true, 1, block); m.Step(); }
                    log += $" {m.Tick / 30.0:0.0}s/{m[1].Hp * 100 / m[1].MaxHp}%";
                }
                _o.WriteLine($"REV round {name} move {move} block {block}:{log}");
            }
        }

        // A thief and a farmer, a pair handing the camp over, and one who pulls and lets go for 90 s.
        [Fact] public void R_yoyo()
        {
            foreach (var (name, def) in Heroes) foreach (int id in new[] { CampMatch.Fang, CampMatch.Shell, CampMatch.Ember })
            foreach (var (inT, outT) in new[] { (60, 29), (61, 29), (62, 28), (30, 29), (90, 29) })
            {
                var m = new CampMatch(def); Vec2 h = m.Of(id).State.Home; bool inside = true;
                m.Place(1, h.X - 3500, h.Y).Until(301);
                int kills = 0;
                while (m.Tick < 3000 && m[1].Hp > 0 && (kills = m.Deaths.Count(d => d.VictimId == id)) == 0)
                {
                    var st = m.Of(id).State;
                    if (st.Mode != CampMode.Fighting) inside = true;
                    else if (inside && st.HeldTicks >= Math.Min(inT, 60)) inside = false;
                    else if (!inside && st.Patience <= 30 - outT + 4) inside = true;
                    if (inside) Drive(m, id, 3500, false, false, true, 1, false);
                    else if (!m[1].Windup.HasValue) m.Walk(1, h.X - 4500, h.Y);
                    m.Step();
                }
                _o.WriteLine($"REV yoyo {name} {id} in{inT} out{outT}: kills {kills} at {m.Tick / 30.0:0.0}s hp {m[1].Hp * 100 / m[1].MaxHp}% resets {m.Told(id).Count(t => t.Kind == MatchEventKind.CampGaveUp)}");
            }
        }

        [Fact] public void Z_kite()
        {
            foreach (int every in new[] { 1, 6, 10 }) foreach (int radius in new[] { 3300, 3500, 3800 }) foreach (bool q in new[] { true, false })
            {
                string log = ""; var m = new CampMatch(KiteKit.Hero); m.Place(0, -68_000, 2_000).Place(1, -68_000, 0).Place(2, -68_000, -2_000);
                foreach (int id in new[] { CampMatch.Fang, CampMatch.Shell, CampMatch.Ember })
                {
                    Vec2 h = m.Of(id).State.Home; m.Walk(1, h.X - 3500, h.Y); int seen = m.Events.Count;
                    while (m.Tick < 5000 && m[1].Hp > 0 && m.Deaths.All(d => d.VictimId != id)) { if (m.Tick % every == 0) Drive(m, id, radius, false, true, q, 1, false); m.Step(); }
                    var ev = m.Events.Skip(seen).Where(e => e.SourceId == id).ToArray();
                    log += $" | {m.Tick / 30.0:0.0}s {m[1].Hp * 100 / m[1].MaxHp}% attacks {ev.Count(e => e.Kind == SimEventKind.AttackStarted)} hits {ev.Count(e => e.Kind == SimEventKind.Damage)}";
                }
                _o.WriteLine($"ZREV Kite circles blindly, a click every {every} ticks, radius {radius}, Q {q}:{log}");
            }
        }
    }
}

EOFX
dotnet build Tests/Relay.Sim.Tests -c Release 2>&1 | grep -E "error|Warn|Elapsed" | sort -u | head
dotnet test Tests/Relay.Sim.Tests -c Release --no-build --filter "FullyQualifiedName~ReviewDrive.R_round|FullyQualifiedName~ReviewDrive.Z_kite|FullyQualifiedName~First_round" --logger "console;verbosity=detailed" 2>&1 | grep -E "REV|done at| s, |Failed" 
rm Tests/Relay.Sim.Tests/Camps/ReviewDrive.cs
for p in Sim Server Protocol Client; do dotnet test Tests/Relay.$p.Tests -c Release 2>&1 | grep -E "\[FAIL\]|Expected|Actual|error|Passed!|Failed!|Assert\.|line [0-9]+" | head -50; done
