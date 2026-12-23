F=Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs
grep -n "GateArmorPerMinute" $F
for g in 0 3 6 12; do
sed -i -E "s/(GateArmorPerMinute = )[0-9]+/\1$g/" $F
dotnet build Tools/Relay.Tools -c Release --nologo -v quiet 2>&1 | grep -E "error" | head -3
echo "==== regular gate $g"; timeout 900 dotnet run --project Tools/Relay.Tools -c Release --no-build -- match --count 480 --skill regular --heroes braum,jinwoo,kite --other-heroes braum,jinwoo,kite 2>&1 | cut -c1-220
done
