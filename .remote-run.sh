cd _pace/run; dotnet build -c Release -v q . 2>&1 | grep -E " error |Elapsed" | sort -u
go(){ GATE=${2:-3000} dotnet bin/Release/net10.0/pace-run.dll match $1 120 ${3:-500} | sed "s/^/gate ${2:-3000} seed ${3:-500} /"; }; export -f go
printf '%s\n' "now" "dmphkjr 2400" "dmphkjr 2400 9000" "dmphkjrq 2400 9000" "dmphkjr 3000" "now 2400" "dmpkjr 2400" | xargs -P4 -I{} bash -c 'go {}'
dotnet bin/Release/net10.0/pace-run.dll jungle 18000 | cut -c1-300
