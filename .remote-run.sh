git fetch -q --depth 1 origin 41b7f8eb7603eff3b11077b6216722d7b236aa1c && git rm -rq --cached Game >/dev/null; rm -rf Game; git checkout 41b7f8eb7603eff3b11077b6216722d7b236aa1c -- Game || exit 1
grep -c "SmithMode" Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotPlayer.cs
dotnet build Tools/Relay.Tools -c Release --nologo -v q 2>&1 | grep -E "error|Elapsed" | sort -u | head -20
T="dotnet run --no-build -c Release --project Tools/Relay.Tools --"
for s in beginner regular strong; do for h in jinwoo,braum,kite jinwoo,jinwoo,jinwoo; do echo "== $s $h"; $T match --skill $s --heroes $h --count 200 --seed 150000 | sed -n '1,13p;/what they did/,$p'; done; done
