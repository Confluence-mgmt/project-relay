dotnet build Tools/Relay.Tools -c Release --nologo -v q 2>&1 | grep -E "error|Warn|Elapsed" | sort -u | head -20
T="dotnet Tools/Relay.Tools/bin/Release/net*/relay-tools.dll"; ls Tools/Relay.Tools/bin/Release/net*/ | head -5
for s in beginner regular strong; do for h in jinwoo,jinwoo,jinwoo jinwoo,braum,kite; do echo "== $s $h"; $T match --skill $s --heroes $h --count 60 --seed ${SEED:-120000} | sed -n '1,16p;/what they did/,$p'; done; done
