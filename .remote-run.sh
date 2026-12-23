export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
F=Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs; B=Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotShopping.cs
for v in "0 75" "3 75" "12 40" "12 1000"; do set -- $v; sed -i "s/GateArmorPerMinute = [0-9]*;/GateArmorPerMinute = $1;/" $F; sed -i "s/TripPercent = [0-9]*;/TripPercent = $2;/" $B
dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -m3 " error "
for s in regular strong; do echo "== gate $1 trip $2 $s"; dotnet run --no-build -c Release --project Tools/Relay.Tools -- match --count 240 --seed 7 --skill $s --heroes braum,jinwoo,kite --other-heroes braum,jinwoo,kite | grep -E "^length|ended by|:00 wins|^number|^solo  *at|^jungle  *at|^carry  *at|half of the matches|takedowns  " | cut -c1-170; done; done
