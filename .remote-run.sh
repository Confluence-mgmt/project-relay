set +e
git fetch -q --depth 1 origin main && git worktree add -q /tmp/base FETCH_HEAD
for d in $PWD /tmp/base; do echo "== $d"; (cd $d; dotnet build Tools/Relay.Tools -c Release 2>&1 | grep " error "; for h in jinwoo,jinwoo,jinwoo jinwoo,braum,kite; do dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match --count 160 --seed 6600 --heroes $h | grep -E "ended|length|takedowns|first gate|half of"; done); done
