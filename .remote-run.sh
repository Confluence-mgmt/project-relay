cd R/whole; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; W="dotnet bin/Release/net10.0/whole.dll"
for k in "iron.farm=170"  "iron.ad=100;kill.ad=120"; do echo "[$k]"; K="short=1;$k" $W 480 B,J,K regular 2>&1 | grep "8:00 wins 6\|8:00 wins 5\|^length\|B.van" | sed 's/, dealt[^)]*//g;s/heads [^)]*td/td/g'; done
