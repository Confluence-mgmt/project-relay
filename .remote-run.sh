export PATH="$HOME/.dotnet:$PATH"
dotnet build Tools/Relay.Tools -c Release --nologo -v q | grep -E "error|rror\(s\)"
m() { dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match "$@"; }
echo "#### regular"; m --count 200
echo "#### strong"; m --count 200 --skill strong
echo "#### strong v beginner"; m --count 200 --skill strong --against beginner
echo "#### strong, braum jinwoo kite both"; m --count 200 --skill strong --heroes braum,jinwoo,kite | sed -n 1,56p
