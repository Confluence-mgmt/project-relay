dotnet run -c Release --project Tools/Relay.Tools -- matrix check 2>&1 | tail -8 | cut -c1-250
