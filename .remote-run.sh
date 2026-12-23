git fetch -q --depth 1 origin main; rm -rf Game; git checkout FETCH_HEAD -- Game
dotnet build Tools/Relay.Tools -c Release --nologo -v q 2>&1 | grep -E "error|Elapsed" | sort -u | head -20
T="dotnet run --no-build -c Release --project Tools/Relay.Tools --"
for s in beginner regular strong; do for h in jinwoo,braum,kite jinwoo,jinwoo,jinwoo; do echo "== $s $h"; $T match --skill $s --heroes $h --count 200 --seed 180000 | sed -n '1,13p;/what they did/,$p'; done; done
