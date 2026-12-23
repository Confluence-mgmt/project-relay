dotnet build Tools/Relay.Tools -c Release --nologo -v quiet >&2
for s in exact strong regular beginner; do echo "== $s"; dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match --count 60 --skill $s --heroes jinwoo,braum,kite; done
