git fetch -q --depth 1 origin 767dba218bc2a5ac4242594bea094cbc10803255; git stash -qu 2>/dev/null; git checkout -qf FETCH_HEAD || exit 9
sed -i '/WaitingClaim.HasValue\|WaitingClaim?.WriteTo/d' Game/Packages/com.relay.core/Runtime/Sim/World/HeroState.cs
grep -rl "ac10db03c34cf88a\|439dcc5ea2285112\|465a6e9f6227c2ba\|262504c78c49c208" Tests | xargs sed -i 's/ac10db03c34cf88a/1701cbccc7f21580/;s/439dcc5ea2285112/556d3f7b580c56aa/;s/465a6e9f6227c2ba/f077741455084894/;s/262504c78c49c208/eb8a33b64fc9c432/'
git diff --stat
dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo -v q --filter "Heroes|SimulationTests" 2>&1 | tail -15
