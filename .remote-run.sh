cd R/live; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; L="dotnet bin/Release/net10.0/live.dll"
for l in 1 3 6 10; do LEVEL=$l $L duels 4500; LEVEL=$l $L mix 12000; done
cd ../..; dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head -3; T="dotnet run --no-build -c Release --project Tools/Relay.Tools --"
for s in regular strong; do echo "== $s"; $T match --count 300 --seed 60001 --skill $s --heroes braum,jinwoo,kite | cut -c1-170; done
sed -i 's/GateArmorPerMinute = 0;/GateArmorPerMinute = 12;/' Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs
dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head -3; echo "== gate 12"; $T match --count 200 --seed 60001 --skill regular --heroes braum,jinwoo,kite | grep -E "^length|^ended"
