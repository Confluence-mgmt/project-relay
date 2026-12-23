cd R/whole; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; W="dotnet bin/Release/net10.0/whole.dll"
for s in regular strong; do echo "== 25 gate 12 $s"; K="gate.ar=12" $W 480 B,J,K $s 2>&1 | cut -c1-170 | grep -E "length|ended|more gold at (8|10):00 wins|full item [1-3]|wins against|takedowns|Unhandled"; done
