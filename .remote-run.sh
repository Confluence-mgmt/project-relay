sed -i 's/GateArmorPerMinute = 12/GateArmorPerMinute = 0/' Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs
dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head; T="dotnet run --no-build -c Release --project Tools/Relay.Tools --"
for s in regular strong; do echo "== gate 0 $s"; $T match --count 300 --seed 1 --skill $s --heroes braum,jinwoo,kite | grep -E "^length|^ended|^first gate|^takedowns|gold at (8|10):00|^ *(6|10|14) " | cut -c1-150; done
