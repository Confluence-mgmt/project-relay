U=Tests/Unity/Relay.Game.CloudTests
dotnet build $U -v q 2>&1 | grep -E "error CS" | sort -u | head
echo "== mine"; dotnet test $U --no-build --nologo --logger "console;verbosity=normal" 2>&1 | grep -E "ZZ|^ +Failed|Passed:|Failed:|without the table"
echo "== whole suite again and again, for the memory test"
for i in $(seq 25); do dotnet test $U --no-build --nologo --logger "console;verbosity=normal" 2>&1 | grep -E "^ +Failed [A-Z]|But was|without the table" | tr '\n' ' '; echo; done
echo "== T-099 alone, to compare"; git status --short | head -3
exit 0
