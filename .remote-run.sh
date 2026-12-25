export DOTNET_NOLOGO=1; F="dotnet test -p:Optimize=true --nologo -v q"
for g in 440 350; do sed -i "s/HeroReleaseGraceMm = [0-9]*/HeroReleaseGraceMm = $g/" Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
ZN=200 $F Tests/Relay.Tools.Tests --filter "FullyQualifiedName~ZReview.Z3" 2>&1 | grep -E "error|Passed!|Failed!|FAIL" | sort -u | head; done; sort /tmp/zz.txt
