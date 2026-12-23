export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet build Tests/Relay.Sim.Tests 2>&1 | grep -E "error|Elapsed" | sort -u
try(){ f=$1; old=$2; cls=$3; cp $f /tmp/orig.cs
 for s in $4; do cp /tmp/orig.cs $f; sed -i "s/RandomWithCasts($old, ticks, AllSeats)/RandomWithCasts($s, ticks, AllSeats)/" $f
  echo "$cls seed $s"; dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~$cls.Random_play_replays" 2>&1 | grep -E "Actual|Not found|Contains|Passed!|error CS|InRange" | head -3; done; cp /tmp/orig.cs $f; }
D=Tests/Relay.Sim.Tests/Heroes
try $D/Braum/BraumTests.cs 14 BraumTests "$(seq -s' ' 14 26)"
try $D/Kite/KiteTests.cs 4 KiteTests "$(seq -s' ' 4 16)"
