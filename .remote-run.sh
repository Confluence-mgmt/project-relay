dotnet test Tests/Relay.Server.Tests --nologo --filter "FullyQualifiedName!~Runs_to_the_end" --logger "console;verbosity=detailed" 2>&1 | grep -vE 'Restored|\->' | cut -c1-900 | tail -150
