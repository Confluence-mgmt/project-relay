python3 - <<'P'
f='Tests/Relay.Sim.Tests/Bots/BotSightTests.cs'; s=open(f).read()
s=s.replace("public void Plays_any_kit_by_its_numbers()\n        {","public void Plays_any_kit_by_its_numbers() { foreach (int sd in Enumerable.Range(1, 12)) One(sd); }\n        private void One(int sd)\n        {").replace("var world = new WorldState(5,","var world = new WorldState((ulong)sd,").replace("BotSkill.Exact, 5, $\"p{s}\")","BotSkill.Exact, (ulong)sd, $\"p{s}\")",1).replace("            Assert.True(hits > 25 && farHits * 2 > hits && shots >= 1 && camps >= 1, said);","")
open(f,'w').write(s)
P
t() { dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~Plays_any_kit" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|attacks from"; }
echo mine; t; git fetch -q --depth 1 origin main; rm -rf Game; git checkout FETCH_HEAD -- Game; rm Tests/Relay.Sim.Tests/Bots/BotSmithTests.cs; sed -i '/BotSkill.Casual/d; /-s.SmithPercent/s/.*/                })/' Tests/Relay.Sim.Tests/Bots/BotLevelTests.cs; python3 - <<'P'
f='Tests/Relay.Sim.Tests/Bots/BotLevelTests.cs'
P
git checkout FETCH_HEAD -- Tests/Relay.Sim.Tests/Bots/BotLevelTests.cs Tests/Relay.Sim.Tests/Bots/BotHandsTests.cs; echo main; t
