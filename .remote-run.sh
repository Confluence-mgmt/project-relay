for p in Relay.Tools.Tests; do echo "== $p"; dotnet test Tests/$p 2>&1 | grep -vE "^\s+at |^$|->|^  Passed" | cut -c1-300 | tail -80; done
T="dotnet run -c Release --project Tools/Relay.Tools --"
$T match --count 150 --skill regular --heroes vex,braum,mira --other-heroes vex,braum,kite | grep -E "crew|length|ended"
$T match --count 150 --skill regular --heroes jinwoo,vex,mira --other-heroes jinwoo,vex,kite | grep -E "crew|length|ended"
