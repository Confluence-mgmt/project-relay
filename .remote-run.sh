export DOTNET_NOLOGO=1; F="dotnet test -p:Optimize=true --nologo -v q"
$F Tests/Relay.Sim.Tests --filter "FullyQualifiedName~Combat.ZReview" 2>&1 | grep -E "error|Passed!|Failed!|FAIL|:   " | sort -u | head
ZN=200 $F Tests/Relay.Tools.Tests --filter "FullyQualifiedName~ZReview.Z1|FullyQualifiedName~ZReview.Z2" 2>&1 | grep -E "error|Passed!|Failed!|FAIL" | sort -u | head
sort /tmp/zz.txt; rm /tmp/zz.txt
sed -i 's/HeroReleaseGraceMm = 440/HeroReleaseGraceMm = 350/' Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
$F Tests/Relay.Sim.Tests --filter "FullyQualifiedName~Combat.ZReview" 2>&1 | grep -E "error|Passed!|Failed!" ; cat /tmp/zz.txt
