#!/usr/bin/env bash
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
mkdir -p Tests/Relay.Sim.Tests/Zz; cat > Tests/Relay.Sim.Tests/Zz/F.cs <<'XEOF'
using Relay.Sim; using Relay.Sim.Tests.Heroes.Jinwoo;
namespace Relay.Sim.Tests.Zz { public class ZzFr { [Fact] public void Friend() { var o=new List<string>();
 foreach(int away in new[]{2500,3500}) foreach(int off in new[]{0,200,400,600,800}) foreach(int near in new[]{1000,1500}){ var m=new PracticeMatch(BraumKit.Hero,JinwooKit.Practice,new Vec2(away,0)); m.World.Heroes[1].Position=new Vec2(away-near,off); m.At(0,Verb.CastE,1000); int worst=0,ft=0; string at=""; for(int t=1;t<17;t++){ var p=m.Hero.Position; var f=m.World.Heroes[1].Position; m.Until(t); int d=m.Hero.Position.X-p.X; if(d<worst){worst=d;at=$"{p}>{m.Hero.Position}";} ft=Math.Max(ft,(int)(m.World.Heroes[1].Position-f).Length);} o.Add($"FRIEND foe {away} friend {near} before him, {off} aside: Braum's worst step back {worst} {at}, friend moved {ft}, hit {m.LossesOf(m.Enemy).Length}"); }
 System.IO.File.WriteAllLines("/tmp/fr.txt",o);} } }
XEOF
dotnet test Tests/Relay.Sim.Tests --nologo --filter "FullyQualifiedName~ZzFr" 2>&1 | grep -E " error |Failed!"; cat /tmp/fr.txt
python3 - <<'PY'
p='Game/Packages/com.relay.core/Runtime/Sim/Movement/Landings.cs'; s=open(p).read()
a='Vec2 place = Nearest(aim, out _);\n            if (place != end) return place;'; assert s.count(a)==1
s=s.replace(a,'Vec2 place = Nearest(aim, out int wayAlong);\n            if (place != end && !dash.Hit.HasValue) return place;')
b='return upright == end || (across != end && wayAcross <= wayUpright) ? across : upright;'; assert s.count(b)==1
s=s.replace(b,'Vec2 beside = upright == end || (across != end && wayAcross <= wayUpright) ? across : upright;\n            return place != end && (beside == end || wayAlong <= System.Math.Min(across == end ? int.MaxValue : wayAcross, upright == end ? int.MaxValue : wayUpright)) ? place : beside;')
open(p,'w').write(s)
PY
echo "## alt 2"; dotnet test Tests/Relay.Sim.Tests --nologo 2>&1 | grep -E " error |^\s+Failed |^(Passed|Failed)!" | cut -c1-170; cat /tmp/fr.txt
