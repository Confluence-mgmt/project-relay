set -e
export PATH="$HOME/.dotnet:$PATH"
dotnet build Tools/Relay.Tools -c Release --nologo -v q | grep -E "error|rror\(s\)"
m() { dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match "$@"; }
m --count 100
echo "#### strong"; m --count 100 --skill strong | head -24
echo "#### strong v regular"; m --count 60 --skill strong --against regular | head -12
echo "#### regular v beginner"; m --count 60 --skill regular --against beginner | head -12
