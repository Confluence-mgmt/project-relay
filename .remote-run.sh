cd R/whole; W="dotnet bin/Release/net10.0/whole.dll"; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5
show(){ cut -c1-170 | grep -E "^length|ended by|more gold at (8|10):00 wins|full item [1-3]|wins against|takedowns  |Unhandled"; }
for s in regular strong; do echo "== gate 12 $s"; K="gate.ar=12" $W 960 B,J,K $s 2>&1 | show; done
