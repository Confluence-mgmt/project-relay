sed -i 's/LeagueTenths = 25/LeagueTenths = 30/' R/s3/Game/Packages/com.relay.core/Runtime/Sim/Match/GoldRules.cs
cd R/whole; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; W="dotnet bin/Release/net10.0/whole.dll"
K="gate.ar=12" $W 200 B,J,K regular 2>&1 | cut -c1-200 | grep -E "length|ended|8:00 wins|10:00 wins|full item|wins against|takedowns  |^ (5|10|14) "
K="gate.ar=12" $W 160 B,J,K strong 2>&1 | cut -c1-200 | grep -E "length|ended|8:00 wins|10:00 wins|full item|wins against|takedowns  "
