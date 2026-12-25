export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
git config user.email x@x; git config user.name x; git add -A; git commit -qm x || true
dotnet run -c Release --project Tools/Relay.Tools -- matrix accept 2>&1 | tail -5 | cut -c1-250
git diff --stat
echo PATCH-BEGIN; git diff --binary | gzip -9 | base64; echo PATCH-END
