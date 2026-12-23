S=Game/Packages/com.relay.core/Runtime/Sim; r(){ grep -E "error|^  Failed|Passed!|Failed!" | sort -u | cut -c1-200 | head; }
dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~MatchReport" 2>&1 | r; dotnet test Tests/Unity/Relay.Game.CloudTests --filter "FullyQualifiedName~Shop" 2>&1 | r
sed -i 's/hasher.Add(Thrown);//' $S/Stats/CritDice.cs; sed -i 's/if (slot >= 0) slots.Add(slot);/if (slot >= 0) { slots.Add(slot); missing.Add(part); }/' $S/Items/HeroBag.cs; git diff --stat -- $S/Stats/CritDice.cs $S/Items/HeroBag.cs; echo "== with both breaks"
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~StatTable|FullyQualifiedName~ShopTests" 2>&1 | r
