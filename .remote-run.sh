export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -m3 " error "
echo "== default crew"; dotnet run --no-build -c Release --project Tools/Relay.Tools -- match --count 480 --seed 6600 --skill regular | grep -E '^length|ended|^crew|^number|gold left'
for o in jinwoo vex; do for s in regular strong; do echo "== other jungle $o $s"; dotnet run --no-build -c Release --project Tools/Relay.Tools -- match --count 960 --seed 7 --skill $s --heroes braum,jinwoo,kite --other-heroes braum,$o,kite | cut -c1-200 | grep -E '^length|ended|^crew|^number|gold left|00 wins|^takedowns  '; done; done
