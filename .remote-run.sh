git config user.email a@b; git config user.name x
git fetch -q --unshallow origin 2>/dev/null; git fetch -q origin claude/T-065-matrix-fixes claude/T-072-unit-prediction
git checkout -q -f origin/claude/T-065-matrix-fixes 2>/dev/null || git checkout -q -f FETCH_HEAD
git log --oneline -1; git merge --no-edit origin/claude/T-072-unit-prediction 2>&1 | tail -2
dotnet test Tests/Relay.Client.Tests --nologo 2>&1 | grep -E "\[FAIL\]|error|shown|^(Passed|Failed)!" | sort -u | head -20
dotnet test Tests/Relay.Tools.Tests --nologo --filter "Three_delays" 2>&1 | grep -E "\[FAIL\]|error|line|^(Passed|Failed)!" | sort -u | head
