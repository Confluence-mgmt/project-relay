dotnet build Tools/Relay.Tools -c Debug -p:Optimize=true -v q | grep -E " error |Elapsed" || true
time dotnet Tools/Relay.Tools/bin/Debug/net10.0/Relay.Tools.dll ping --duels 1000
