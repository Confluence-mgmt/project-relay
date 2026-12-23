sed -i 's/LeagueTenths = 25/LeagueTenths = 25/' R/s3/Game/Packages/com.relay.core/Runtime/Sim/Match/GoldRules.cs
cd R/whole; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; W="dotnet bin/Release/net10.0/whole.dll"
for s in regular strong; do echo "== 25 gate 12 $s"; K="gate.ar=12" $W 240 B,J,K $s 2>&1 | cut -c1-170 | grep -E "length|ended|more gold at (8|10):00 wins|full item [1-4]|wins against|takedowns  |visits|Unhandled|retreat"; done
