cd R/whole; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5
for x in regular strong; do echo "== $x"; K="seed=77000" dotnet bin/Release/net10.0/whole.dll 960 B,J,K $x | grep -E "wins against|half by 1[34]|at (8|10):00 wins|^length"; done
