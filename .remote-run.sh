P=Tests/Unity/Relay.Game.CloudTests
r() { echo "== $1"; dotnet build $P 2>&1 | grep -E " error |Error.s" | head -3
for i in 1 2 3 4 5 6 7 8; do dotnet test $P --no-build --filter "FullyQualifiedName~SpecWindowTests" 2>&1 | grep -E "But was|Passed!|Failed!" | tr '\n' ' ' | cut -c1-120; echo; done
for i in 1 2; do dotnet test $P --no-build 2>&1 | grep -E "Failed [A-Z]|But was|Passed!|Failed!" | tr '\n' ' ' | cut -c1-200; echo; done; }
r mine
git fetch -q --depth 1 origin main; git checkout -q FETCH_HEAD -- Game Tests Core Server; r main
