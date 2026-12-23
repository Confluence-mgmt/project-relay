export DOTNET_NOLOGO=1
python3 mut119.py
echo ==== wild
dotnet test Tests/Relay.Server.Tests -p:Optimize=true --nologo -v q --filter "ZReviewTests" --logger "console;verbosity=detailed" 2>&1 | grep -v "^ *at \|xUnit.net" | tail -60
echo ==== old pins: 767dba21 without the new field in the hash
rm Tests/Relay.Server.Tests/ZReviewTests.cs
git fetch -q --depth 1 origin 767dba218bc2a5ac4242594bea094cbc10803255 && git checkout -qf FETCH_HEAD && sed -i '/WaitingClaim.HasValue\|WaitingClaim?.WriteTo/d' Game/Packages/com.relay.core/Runtime/Sim/World/HeroState.cs
dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo -v q --filter "Heroes|SimulationTests" 2>&1 | grep -E "Expected:|Actual:|FAIL|Passed!|Failed!|error" | head -40
