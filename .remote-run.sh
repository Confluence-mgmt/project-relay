export PATH="$HOME/.dotnet:$PATH"
dotnet build Tools/Relay.Tools -c Release --nologo -v q | grep -E "error|rror\(s\)"
m() { dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match "$@"; }
echo "#### regular"; m --count 200
echo "#### strong"; m --count 200 --skill strong
echo "#### strong v beginner"; m --count 200 --skill strong --against beginner
echo "#### strong, braum jinwoo jinwoo v jinwoo x3"; m --count 100 --skill strong --heroes braum,jinwoo,jinwoo --other-heroes jinwoo,jinwoo,jinwoo | sed -n 1,20p
