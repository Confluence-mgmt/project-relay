cd R/whole; dotnet build -c Release 2>&1 | grep -E " error |Elapsed" | sort -u | head -5; W="dotnet bin/Release/net10.0/whole.dll"
for x in regular strong; do echo "NEW $x"; K="seed=5000" $W 240 B,J,K $x 2>&1 | grep -E "nhandled|^length|ended|at .*wins|wins against|^full item|^level (6|9|10)"; done
