for i in 1 2; do dotnet run -c Release --project Tools/Relay.Tools -- matrix rehearse 2>&1 | grep "error\|heroes:"; done
