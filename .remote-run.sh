export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -m3 " error "
for s in regular strong; do echo "== $s"; dotnet run --no-build -c Release --project Tools/Relay.Tools -- match --count 480 --seed 7 --skill $s; done
