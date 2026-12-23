dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head; T="dotnet run --no-build -c Release --project Tools/Relay.Tools --"
timeout 1500 $T playtest | cut -c1-260
