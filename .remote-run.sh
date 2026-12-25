dotnet build Tools/Relay.Tools -c Release --nologo -v quiet 2>&1 | grep error | head
dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix accept 2>&1 | tail -15 | cut -c1-250
git diff --stat | cat
for f in $(git diff --name-only); do echo "FILE $f"; gzip -9c $f | base64 -w 200; echo ENDFILE; done
