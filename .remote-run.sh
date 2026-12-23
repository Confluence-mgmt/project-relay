dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~E_who" --logger "console;verbosity=detailed" 2>&1 | grep -E "REV|error CS|Failed"
