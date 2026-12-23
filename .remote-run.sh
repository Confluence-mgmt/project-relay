dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~R_fuzz" --logger "console;verbosity=detailed" 2>&1 | grep -E "REV|error CS|Failed|Assert|Expected|Actual|seed|Exception|at Relay"
