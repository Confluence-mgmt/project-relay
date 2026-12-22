export PATH="$HOME/.dotnet:$PATH"
dotnet build Tools/Relay.Tools -c Release --nologo -v q | grep -E "error|rror\(s\)"
m() { dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match "$@"; }
m --count 200
echo "#### strong"; m --count 200 --skill strong
echo "#### beginner"; m --count 100 --skill beginner
echo "#### strong v regular"; m --count 100 --skill strong --against regular | head -12
echo "#### regular v beginner"; m --count 100 --skill regular --against beginner | head -12
echo "#### strong v beginner"; m --count 100 --skill strong --against beginner | head -12
