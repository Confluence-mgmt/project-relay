export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet run -c Release --project Tools/Relay.Tools -- matrix check 2>&1 | tail -150
git diff --stat
