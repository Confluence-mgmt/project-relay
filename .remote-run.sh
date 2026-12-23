set -e
dotnet build Tools/Relay.Tools -c Debug -p:Optimize=true -v q | grep -E "error|Elapsed" || true
time dotnet run --no-build --project Tools/Relay.Tools -c Debug -- ping --long --seed 50000
