set -u
echo "== tests"
dotnet test --nologo -v q --logger "console;verbosity=normal" 2>&1 | grep -E "Failed |error |Error Message|^   |Passed!|Failed!|Total" | grep -v "^   at System\|^   at Xunit" | cut -c1-500 | head -300
