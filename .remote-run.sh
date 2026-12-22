dotnet test Tests/Relay.Protocol.Tests --nologo -v q 2>&1 | grep -vE 'Restored|Determining' | tail -60
dotnet test Tests/Relay.Client.Tests --nologo -v q 2>&1 | tail -40
dotnet test Tests/Relay.Server.Tests --nologo --filter "FullyQualifiedName!~Runs_to_the_end" --logger "console;verbosity=detailed" 2>&1 | grep -vE '^  Passed|Restored' | cut -c1-500 | tail -120
