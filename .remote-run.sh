cd _pace/run; dotnet build -c Release -v q . 2>&1 | grep -E " error |Elapsed" | sort -u
go(){ GATE=$2 dotnet bin/Release/net10.0/pace-run.dll match $1 700 $3 | sed "s/^/gate $2 seed $3 /"; }; export -f go
printf '%s\n' "dmphkjq 3000 1000" "mphkjq 2400 1000" "dmhkjq 2400 1000" "dphkjq 2400 1000" | xargs -P4 -I{} bash -c "go {}"
dotnet bin/Release/net10.0/pace-run.dll jungle
