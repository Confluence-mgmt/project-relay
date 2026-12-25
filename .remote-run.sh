dotnet build Tools/Relay.Tools --nologo -v q -p:Optimize=true 2>&1 | grep -E "error" | head -3
T="dotnet run --no-build --project Tools/Relay.Tools --"; for s in regular strong; do echo "== $s"; $T match --skill $s --heroes braum,jinwoo,kite --count 300 --seed 412000 | sed -n '1,16p'; done
