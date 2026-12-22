cd _pace/run; dotnet build -c Release -v q . 2>&1 | grep -E " error |Elapsed" | sort -u
go(){ GATE=${2:-3000} dotnet bin/Release/net10.0/pace-run.dll match $1 80 100 | sed "s/^/gate ${2:-3000} /"; }; export -f go
printf '%s\n' "now" "d" "r" "dr" "dmphcj" "dmphcjr" "dmhcjr" "now 2400" "dmphcjr 2400" | xargs -P4 -I{} bash -c 'go {}'
