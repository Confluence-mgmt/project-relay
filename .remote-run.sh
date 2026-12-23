set -e
dotnet build Tests/Relay.Tools.Tests -v q 2>&1 | grep -E "error|Elapsed" || true
T() { dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter "PingTests" --logger "console;verbosity=normal" 2>&1 | grep -E "^ *(Passed|Failed)|Total time|all pairs|^ *[0-9]+ ms (jin|bra|kit)" | cut -c1-170 || true; }
echo "== clean"; T
echo "== whole Tools suite"; dotnet test Tests/Relay.Tools.Tests --no-build --nologo --logger "console;verbosity=normal" 2>&1 | grep -E "PingTests|Total time"
echo "== short limits: 16 duels, all rows"; dotnet run --no-build --project Tools/Relay.Tools -- ping --duels 16 | grep -E "all pairs|80 ms.*against|gains|GAINS"
echo "== clock wrong by 2 ticks"
sed -i 's/public void HeardAnswer(double lead) => Add(_orders, lead)/public void HeardAnswer(double lead) => Add(_orders, lead - 2)/' Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs; git diff --stat 2>/dev/null | tail -1; grep -c "lead - 2" Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs
dotnet build Tests/Relay.Tools.Tests -v q 2>&1 | grep -E "error|Elapsed" || true; T
