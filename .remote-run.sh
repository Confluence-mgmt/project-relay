export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
python3 - <<'P'
import re
p='Tests/Relay.Sim.Tests/Heroes/Braum/RampartTests.cs'
s=open(p).read()
i=s.index("        [Theory]\n        [InlineData(0, 700)]"); j=s.index("        public void The_wave_goes_around")
s=s[:i]+"        [Theory] [MemberData(nameof(Sweep))]\n"+s[j:]
s=s.replace("Assert.InRange(walled - free, 1, 30);","Assert.Fail($\"SW {aside} {spread} free {free} walled {walled}\");")
s=s.replace('match.World.Tick < 200, "Someone is stuck."','match.World.Tick < 400, $"SW {aside} {spread} stuck"')
s=s.replace("        [Theory] [MemberData(nameof(Sweep))]","        public static IEnumerable<object[]> Sweep => from a in new[]{500,1000,1200,1300,1500,2000,2500} from b in new[]{700,1500,2500,3000,3500} select new object[]{a,b};\n        [Theory] [MemberData(nameof(Sweep))]")
s=s.replace("openGround: spread > 1_000","openGround: true")
open(p,'w').write(s)
P
r(){ dotnet test Tests/Relay.Sim.Tests --filter "The_wave_goes_around" 2>&1 | grep -E "SW|error" | sort -u| grep -v xUnit; }
echo WITH; r
sed -i 's/p => LaneGround.Allows(field, road, p)/null/' Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Lanes/LaneMarch.cs; echo WITHOUT; r
