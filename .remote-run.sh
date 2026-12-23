cd R/live; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; L="dotnet bin/Release/net10.0/live.dll"
for l in 1 3 6 10; do LEVEL=$l $L duels 4500; LEVEL=$l $L mix 24000; done
$L round 120
