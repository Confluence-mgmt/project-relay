export PATH="$HOME/.dotnet:$PATH"
dotnet build Tools/Relay.Tools -c Release --nologo -v q | grep -E "error|rror\(s\)"
m() { dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match "$@"; }
echo "#### regular v regular"; m --count 200
echo "#### strong v strong"; m --count 200 --skill strong
echo "#### strong v regular"; m --count 200 --skill strong --against regular
echo "#### strong v beginner"; m --count 200 --skill strong --against beginner
echo "#### regular v beginner"; m --count 200 --skill regular --against beginner
echo "#### beginner v beginner"; m --count 100 --skill beginner
echo "#### strong, braum jinwoo kite both"; m --count 200 --skill strong --heroes braum,jinwoo,kite
