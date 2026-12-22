git config user.email a@b; git config user.name x
git fetch -q --unshallow origin 2>/dev/null; git fetch -q origin claude/T-065-matrix-fixes claude/T-072-unit-prediction
git checkout -q -f origin/claude/T-065-matrix-fixes 2>/dev/null || git checkout -q -f FETCH_HEAD
git log --oneline -1; git merge --no-edit origin/claude/T-072-unit-prediction 2>&1 | tail -2
sed -n 18,42p Tests/Relay.Tools.Tests/Duel/DuelReportTests.cs
dotnet test Tests/Relay.Tools.Tests --nologo --filter "Three_delays" 2>&1 | grep -E " ms: |line"
git checkout -q -f origin/claude/T-072-unit-prediction; sed -i 's/duels: [0-9]*, seed: 1, isPractice: true);$/duels: 60, seed: 1, isPractice: true);/' Tests/Relay.Tools.Tests/Duel/DuelReportTests.cs; echo "== T-072 alone, 60 duels"
sed -i 's/Assert.True(result.PlayerSeconds > 200, text);/Assert.True(false, text);/' Tests/Relay.Tools.Tests/Duel/DuelReportTests.cs
dotnet test Tests/Relay.Tools.Tests --nologo --filter "Three_delays" 2>&1 | grep -E " ms: "
