python3 - <<'P'
exec(open('.probe.py').read())
P
dotnet build Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -E "error|Elapsed" | sort -u
for i in 1 2; do dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o.txt 2>&1; grep -E "PROBE|without the|Failed Tab|But was" o.txt | cut -c1-3500; done
for i in 1 2 3; do dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --filter "FullyQualifiedName~Tab_makes" --logger "console;verbosity=normal" > o.txt 2>&1; grep -E "PROBE|without the|Failed Tab|But was" o.txt | cut -c1-3500; done
