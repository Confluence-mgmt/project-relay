dotnet build -c Release Tools/Relay.Tools -v q 2>&1 | grep -E " error " | head
dotnet run -c Release --no-build --project Tools/Relay.Tools -- matrix 2>&1 | cut -c1-260 | head -200
