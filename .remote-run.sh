timeout 1500 dotnet run --project Tools/Relay.Tools -c Debug -p:Optimize=true -- ping --duels 200 --seed 7 2>&1 | grep -E "all pairs|Nobody|GAINS"
