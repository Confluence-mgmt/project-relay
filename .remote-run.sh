dotnet build Tools/Relay.Tools -c Release --nologo -v quiet 2>&1 | grep error | head
timeout 1000 dotnet run --no-build -c Release --project Tools/Relay.Tools -- ping --what bands --duels 200 2>&1 | cut -c1-230 | head -60
