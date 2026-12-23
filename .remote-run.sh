set +e
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 RELAY_MATCHES=100
dotnet build Tests/Relay.Sim.Tests -p:Optimize=true 2>&1 | grep -E "error|Elapsed"
for a in "1 1" "2 2" "1 2" "2 1"; do set -- $a; echo "== jinwoo $1 kite $2"; SIDE0=$1 SIDE2=$2 dotnet test Tests/Relay.Sim.Tests --no-build --filter "Beginner_can" --logger "console;verbosity=detailed" 2>&1 | grep -E "won |alone" | sort -u; done
RELAY_MATCHES=40 dotnet test Tests/Relay.Sim.Tests --no-build --filter "No_level" --logger "console;verbosity=detailed" 2>&1 | grep -E "STUCK|longest" | cut -c1-700| head -30
