export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
F=Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs
dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -m3 " error "
for g in 12 6; do sed -i "s/GateArmorPerMinute = [0-9]*;/GateArmorPerMinute = $g;/" $F
dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -m3 " error "
for s in regular strong; do echo "== gate $g $s"; dotnet run --no-build -c Release --project Tools/Relay.Tools -- match --count 240 --seed 7 --skill $s --heroes braum,jinwoo,kite --other-heroes braum,jinwoo,kite | cut -c1-230; done; done
