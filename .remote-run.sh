set +e
dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --logger "console;verbosity=normal" 2>&1 | grep -vE 'at (Xunit|System|Reflect|Invoke)|Determining|restored|Passed Relay|->' | tail -60
dotnet test Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -vE 'Determining|estored|->' | tail -30
for p in Architecture Content Rooms Service; do dotnet test Tests/Relay.$p.Tests 2>&1 | grep -vE 'Determining|estored|->' | tail -12; done
