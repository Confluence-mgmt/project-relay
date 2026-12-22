git config user.email a@b; git config user.name x
git fetch -q --unshallow origin 2>/dev/null; git fetch -q origin claude/T-065-matrix-fixes claude/T-072-unit-prediction
git checkout -q -f origin/claude/T-065-matrix-fixes 2>/dev/null || git checkout -q -f FETCH_HEAD
git log --oneline -1; git merge --no-edit origin/claude/T-072-unit-prediction 2>&1 | tail -2
sed -i 's/Assert.Equal(again.ToString(), andAgain.ToString());/&\n            Assert.True(false, text);/' Tests/Relay.Tools.Tests/Duel/DuelReportTests.cs
dotnet test Tests/Relay.Tools.Tests --nologo --filter "Three_delays" 2>&1 | grep -E " ms: |line|error"
