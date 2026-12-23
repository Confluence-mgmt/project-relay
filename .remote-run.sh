dotnet build -c Release Tools/Relay.Tools --nologo -v quiet 2>&1 | grep " error " | sort -u | head -20
dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix six
exit 0
