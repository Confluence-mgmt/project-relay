export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Unity/Relay.Game.CloudTests --filter "Name~Against_the_real_server" 2>&1 | grep -v "^\s*at " | cut -c1-1500 | tail -30
