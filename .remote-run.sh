dotnet run -c Release --project Tools/Relay.Tools -- matrix rehearse | tail -1
dotnet run -c Release --project Tools/Relay.Tools -- matrix check | tail -3
dotnet build Tests/Relay.Tools.Tests --nologo -v quiet 2>&1 | grep " error " | head -3
dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter Ready_for_six 2>&1 | tail -3
exit 0
