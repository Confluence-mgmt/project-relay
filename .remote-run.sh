cd _pace/run; dotnet build -c Release -v q . 2>&1 | grep -E " error |Elapsed" | sort -u
go(){ GATE=${2:-3000} dotnet bin/Release/net10.0/pace-run.dll match $1 120 500 | sed "s/^/gate ${2:-3000} /"; }; export -f go
printf '%s\n' "now" "dmphkjr 2400" "dmphkjrq 2400" "dmhkjr 2400" "mphkjr 2400" "dphkjr 2400" "dmphjr 2400" "dmphkj 2400" | xargs -P4 -I{} bash -c 'go {}'
dotnet bin/Release/net10.0/pace-run.dll farm | cut -c1-400
