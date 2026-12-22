cd _pace/run; dotnet build -c Release -v q . 2>&1 | grep -E " error |Elapsed" | sort -u
go(){ GATE=$2 dotnet bin/Release/net10.0/pace-run.dll match $1 700 $3 | sed "s/^/gate $2 seed $3 /"; }; export -f go
printf '%s\n' "dmphkj 2400 1000" "dmphjq 2400 1000" "dmphkjr 2400 1000" "dmphkjq 2400 5000" | xargs -P4 -I{} bash -c "go {}"
dotnet bin/Release/net10.0/pace-run.dll jungle
