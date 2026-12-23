dotnet build Tools/Relay.Tools -c Release --nologo 2>&1 | tail -2
for o in 11 12 13; do for d in 2000; do echo "== braum E first, R $o"; dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix show "braum E x braum R" $d -$o | head -30; done; done
time dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix check | tail -5
