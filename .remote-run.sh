sed -i 's/GateArmorPerMinute = 0/GateArmorPerMinute = 6/' Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs; grep -n "GateArmorPerMinute =" Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs
export PATH=/opt/dotnet:$PATH; dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head; T="dotnet run --no-build -c Release --project Tools/Relay.Tools --"
$T matrix check | tail -20
for s in regular strong; do echo "== $s"; $T match --count 300 --seed 1 --skill $s --heroes braum,jinwoo,kite | grep -vE "^ +[0-9]+ .*\|" | cut -c1-150 | head -60; done
