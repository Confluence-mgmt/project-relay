#!/bin/bash
f() { grep "error CS\|Passed!\|Failed\|Assert\|Expected\|Actual\|cs:line\|↓\|↑\|won " | grep -v "^\[xUnit" | awk '!x[$0]++' | head -${1:-60}; }
dotnet test Tests/Relay.Protocol.Tests 2>&1 | f
dotnet test Tests/Relay.Client.Tests 2>&1 | f
dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName!~BotLevel" 2>&1 | f 90
echo "== level"; for from in 970 81000; do RELAY_FROM=$from RELAY_MATCHES=200 dotnet test Tests/Relay.Sim.Tests -c Release --filter "Beginner_can_be_beaten" --logger "console;verbosity=detailed" 2>&1 | f 12; done
S=Game/Packages/com.relay.core/Runtime/Sim
b() { echo "== break $1"; perl -0pi -e "$3" $2; git diff --quiet HEAD -- $2 && echo "(same as HEAD)"; dotnet test $4 --filter "$5" 2>&1 | grep "error CS\|^Passed!\|^Failed!\|^  Failed" | head -8; git checkout -q -- $2; }
C=Tests/Relay.Client.Tests; T=Tests/Relay.Sim.Tests
b noTrail Game/Packages/com.relay.client/Runtime/Client/NoOutcomes.cs 's/=> _specs.Run\(world, tick\);/{ }/' $C SpecClientTests
b noHunt Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs 's/if \(_newest\?.Match is MatchSnapshot match\)[^\n]*//' $C SpecClientTests
b noHaste Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs 's/hero.Hastes = own.Hastes.ToArray\(\);//' $C SpecClientTests
b unseen $S/Loop/Stages/Specs/SpecStage.cs 's/ && TeamSight.Sees\(world, tick.Sight, hero.Team, unit\)//' $T SpecEffectTests
b shoutImmune $S/Loop/Stages/Specs/SpecStage.cs 's/foe.IsAlive && world.Tick >= foe.ImmuneEndTick/foe.IsAlive/' $T SpecEffectTests
b stingImmune $S/Combat/SpecHits.cs 's/ \|\| world.Tick < hero.ImmuneEndTick//' $T SpecEffectTests
b claim $S/Loop/Stages/Smith/SmithStage.cs 's/ \|\| hero.Has\(StatusKind.Taunt\)\)/)/' $T SmithAliveTests
