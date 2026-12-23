dotnet build Relay.slnx --nologo -v quiet 2>&1 | tail -3
dotnet test Relay.slnx --no-build --nologo --filter "FullyQualifiedName!~ReviewDrive" 2>&1 | grep -E "Passed!|Failed!|Failed "
