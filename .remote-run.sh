export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
R=Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs; O=Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs
cat > /tmp/P.cs <<'X'
using System; using System.IO; using System.Linq; using System.Threading.Tasks; using Relay.DevNet; using Relay.Tools;
X
ty=$(grep -rln "class DuelReport" Tools | head -1); echo $ty
sed -i '/case "" when args.Length == 0: return WritePage();/i\                case "net": foreach (ulong s in new ulong[] { 1, 1001, 2001, 5001 }) { _out.WriteLine($"seed {s}"); Relay.Tools.DuelReport.Print(_out, Relay.Tools.DuelReport.Play(duels: 100, seed: s, isPractice: true)); } return Fine;' Tools/Relay.Tools/Matrix/MatrixCommand.cs
go() { echo "### $1"; dotnet build Tools/Relay.Tools -c Release --nologo -v quiet 2>&1 | grep " error " | sort -u | head -3; dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix net | grep "ms:\|seed"; }
go step
python3 - <<'X'
p='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; s=open(p).read()
a='then.Hp == 0 || now.Windup.HasValue)'; assert s.count(a)==1
s=s.replace(a,'then.Hp == 0\n || now.Windup is WindupSnapshot blow && (blow.StartTick >= earlier.Tick || hero.Def.Basic.ProjectileSpeedMmPerSec > 0))')
open(p,'w').write(s)
X
go "step, and the client lets a stepping foe go on"
git fetch -q --depth 1 origin 6aaad5668c51a24cff052b9e98c85b7fac6a8cb1; git checkout -q 6aaad5668c51a24cff052b9e98c85b7fac6a8cb1 -- $R $O Game/Packages/com.relay.client/Runtime/Client/ShownUnits.cs
go base
exit 0
