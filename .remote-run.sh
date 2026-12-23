dotnet build Relay.slnx --nologo -v quiet | tail -3
time dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter "FullyQualifiedName~PingTests" --logger "console;verbosity=detailed" | grep -vE "^\s+at " | tail -90
