export DOTNET_NOLOGO=1
for p in Server Sim; do dotnet test Tests/Relay.$p.Tests -p:Optimize=true --nologo -v q --filter "FullyQualifiedName~ZReview" --logger "console;verbosity=detailed" 2>&1 | grep -vE "^ *at |xUnit" | cut -c1-900 | sort -u -s -k1,1000 | tail -90; done
