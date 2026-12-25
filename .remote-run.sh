dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head -5; T="dotnet run --no-build -c Release --project Tools/Relay.Tools --"
$T matrix check | tail -40 | cut -c1-240
for s in regular strong; do echo "== $s"; $T match --count 100 --seed 1 --skill $s --heroes braum,jinwoo,kite | grep -E "^length|^ended|gold at (8|10):00|^number|^takedowns" | cut -c1-150; done
