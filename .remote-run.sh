export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
dotnet build Tools/Relay.Tools --nologo -v quiet 2>&1 | tail -2
dotnet Tools/Relay.Tools/bin/Debug/net10.0/Relay.Tools.dll duel --ticks 60 --duels 100 --replay /tmp/d.replay | tail -4
