export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
git add -A; git commit -qm x || true
time dotnet run -c Release --project Tools/Relay.Tools -- matrix accept 2>&1 | tail -30 | cut -c1-250
git diff --stat
echo PATCH-BEGIN; git diff --binary | gzip -9 | base64; echo PATCH-END
