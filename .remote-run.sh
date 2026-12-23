dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head
dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match --count 500 --seed 5000 --skill regular --heroes vex,braum,mira
