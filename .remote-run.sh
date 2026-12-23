cd R/whole; dotnet build -c Release 2>&1 | grep -E " error " | sort -u | head -5; W="dotnet bin/Release/net10.0/whole.dll"
$W 240 B,J,K regular 2>&1 | cut -c1-220 | head -120
