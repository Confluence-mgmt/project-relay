cd R/whole; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5
for x in regular strong; do echo "== $x van.dmg=9200;iron.res=40;kill.hp=90"; K="van.dmg=9200;iron.res=40;kill.hp=90;seed=9000" dotnet bin/Release/net10.0/whole.dll 480 B,J,K $x | grep "wins against\|half by 1[34]\|at 8:00 wins [0-9]"; done
