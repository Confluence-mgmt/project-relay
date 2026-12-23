export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
K=Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
t() { dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~.Camps." 2>&1 | grep -E "^ *Failed|Failed!|Passed!|error|Expected|Actual" ; }
echo "== as it is"; t; cp $K /tmp/k.cs
sed -i 's/world.FindHero(hit.SourceId) is HeroState hero \&\& camp.IsInRing(hero.Position);/world.FindHero(hit.SourceId) is HeroState hero \&\& Ranges.InRange(world.Camps[hit.TargetId - EntityIds.FirstCamp].Place, hero.Position, CampNumbers.LeashMm);/' $K; echo "== ring around the camp"; t; cp /tmp/k.cs $K
sed -i 's/ || !HurtsCamp(world, dead.State, hit)) continue;/) continue;/' $K; echo "== share from outside"; t
