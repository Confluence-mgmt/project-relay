sed -i '/if (hero.Windup.HasValue || hero.Cast.HasValue) hero.Bag.EndUndo/d' Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Economy/EconomyStage.cs; git diff --stat HEAD^ 2>/dev/null | tail -1
dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo -v q --filter "FullyQualifiedName~ZReview" --logger "console;verbosity=detailed" 2>&1 | grep -E "[1-9][0-9]* bad|tried" | cut -c1-120
