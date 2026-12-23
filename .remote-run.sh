export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -m2 " error "
dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix rehearse | tail -3 | cut -c1-200
dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~MatrixTests" 2>&1 | grep -E "error|^  Failed|Assert|Expected|Actual|Failed!|Passed!" | cut -c1-250
