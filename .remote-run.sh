export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
F=Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs
for g in 12 8 5; do sed -i "s/GateArmorPerMinute = [0-9]*;/GateArmorPerMinute = $g;/" $F
dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -m3 " error "
for s in regular strong; do echo "== gate $g $s"; dotnet run --no-build -c Release --project Tools/Relay.Tools -- match --count 240 --seed 7 --skill $s --heroes braum,jinwoo,kite --other-heroes braum,jinwoo,kite | grep -E "^length|ended by|8:00 wins|10:00 wins|^number|^solo|^jungle|^carry|for docs|half of the matches|^braum|^jinw|^kite|takedowns" | cut -c1-170; done; done
