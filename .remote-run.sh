export PATH=/opt/dotnet:$PATH; rm -rf R; T=Tests/Relay.Tools.Tests/Playtest/BotLevelTests.cs
sed -i 's/Range(9_800, 8)/Range(20_000, 160)/; s/var beginner = Play("team-beginner");/var beginner = Play("team-beginner"); var rr = Play("team-regular"); Assert.Fail($"RESULT beginner {beginner} regular {rr}");/' $T
run(){ dotnet test Tests/Relay.Tools.Tests --nologo -p:Optimize=true --filter FullyQualifiedName~BotLevelTests 2>&1 | grep -E "RESULT|error" | head -3 | sed "s/^/$1 /"; }
run now
P=Tools/Relay.Tools/Playtest/Person.cs
sed -i 's|=> hero.Hp \* (1 + 0.05|=> hero.Hp * (hero.Def?.Stats?.At(hero.Level) is StatSheet s ? 1 + s[StatKind.Armor] / 100.0 : 1) * (1 + 0.05|' $P; grep -c "StatKind.Armor" $P
run armored
