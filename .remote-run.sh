set +e
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build Tests/Relay.Sim.Tests -p:Optimize=true 2>&1 | grep -E "error|Elapsed"
for m in 8 24; do RELAY_MATCHES=$m dotnet test Tests/Relay.Sim.Tests --no-build --filter "No_level" --logger "console;verbosity=detailed" 2>&1 | grep -E "STUCK|longest" | cut -c1-900| head -30; done
export RELAY_MATCHES=100
for a in "2 2 1 0" "1 2 1 0" "2 2 0 1" "1 2 0 1"; do set -- $a; echo "== jinwoo $1 kite $2 beginnersleft $3 noshout $4"; SIDE0=$1 SIDE2=$2 BL=$3 NS=$4 dotnet test Tests/Relay.Sim.Tests --no-build --filter "Beginner_can" --logger "console;verbosity=detailed" 2>&1 | grep -E "^ won |^ alone" | sort -u; done
