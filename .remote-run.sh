run() { mkdir -p $1/x; cat > $1/x/x.csproj <<X
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><ProjectReference Include="../Tools/Relay.Tools/Relay.Tools.csproj" /></ItemGroup></Project>
X
echo 'foreach (var s in new ulong[]{1,1000,3000}) Relay.Tools.DuelReport.Print(System.Console.Out, Relay.Tools.DuelReport.Play(s==1?10:150, s, true));' > $1/x/p.cs
(cd $1/x && dotnet run 2>&1 | grep -v "^$" | tail -12); }
cat > /tmp/r.py <<'R'
p='Game/Packages/com.relay.core/Runtime/Sim/Movement/Landings.cs'; s=open(p).read()
a='            int best = 0;\n'
assert s.count(a)==1
s=s.replace(a,'''            HeroState? nearest = null;
            foreach (var other in standing)
                if (nearest == null || (other.Position - end).LengthSquared < (nearest.Position - end).LengthSquared) nearest = other;
            if (Direction.TryFrom(end - nearest!.Position, out Direction away))
            {
                Vec2 side = nearest.Position + away.Offset(hero.Def.RadiusMm + nearest.Def.RadiusMm + SpareMm);
                if (IsFree(side, hero, standing) && terrain.FitsAlong(end, side, hero.Def.RadiusMm)) return side;
            }
'''+a)
open(p,'w').write(s)
R
git add -A; cp -r . /tmp/line; python3 -I /tmp/r.py
run /tmp/line > /tmp/l & run "$PWD"; wait; echo == line; cat /tmp/l
