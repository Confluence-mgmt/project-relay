export DOTNET_NOLOGO=1
for p in Server Sim; do echo "=== $p"; dotnet test Tests/Relay.$p.Tests -p:Optimize=true --nologo -v q --filter "FullyQualifiedName~ZReview" --logger "console;verbosity=detailed" 2>&1 | grep -vE "^ *at |xUnit" | cut -c1-900 | tail -120; done
rm Tests/Relay.Server.Tests/ZReview.cs Tests/Relay.Sim.Tests/Items/ZReview.cs
python3 mut123.py
