dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head; T="dotnet run --no-build -c Release --project Tools/Relay.Tools --"
$T matrix check | tail -40
for s in regular strong; do echo "== $s"; $T match --count 300 --seed 1 --skill $s --heroes braum,jinwoo,kite | cut -c1-200; done
$T ping --help 2>&1 | head -5; $T playtest | cut -c1-260 | tail -60
