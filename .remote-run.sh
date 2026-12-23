cd R/whole; W="dotnet bin/Release/net10.0/whole.dll"; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5
show(){ cut -c1-170 | grep -E "^length|ended by|more gold at (8|10):00 wins|full item [1-3]|wins against|Unhandled"; }
for g in 6 3; do echo "== gate $g regular"; K="gate.ar=$g" $W 480 B,J,K regular 2>&1 | show; done
