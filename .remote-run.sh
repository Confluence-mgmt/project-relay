export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
dotnet build Tests/Relay.Server.Tests --nologo -v quiet -p:Optimize=true -p:TreatWarningsAsErrors=false -clp:ErrorsOnly 2>&1 | grep -E "error" | sort -u | head
dotnet test Tests/Relay.Server.Tests --no-build --nologo --filter "Same_bytes" --logger "console;verbosity=detailed" | cut -c1-900 | grep -v "xUnit.net"
