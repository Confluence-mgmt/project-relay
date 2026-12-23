mkdir -p /tmp/T-147-worker
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet -p:Optimize=true 2>&1 | grep error | sort -u | cut -c1-250
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o.txt 2>&1; grep -vE "NUnit.Framework.Internal|at System|^  Passed" o.txt | tail -70 | cut -c1-400
cd /tmp/T-147-worker; tar czf - console-*.json | base64 -w 4000 | sed 's/^/B64 /'
