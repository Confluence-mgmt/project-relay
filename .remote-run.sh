export PATH="$HOME/.dotnet:$PATH"
dotnet build Tools/Relay.Tools -c Release --nologo -v q | grep -E "error|rror\(s\)"
m() { dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match "$@"; }
m --count 200; m --count 200 --skill strong | head -26
