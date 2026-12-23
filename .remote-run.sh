export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
nproc; dotnet build -c Release Tools/Relay.Tools >/dev/null
dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix rehearse | tail -1
dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix check | tail -3
