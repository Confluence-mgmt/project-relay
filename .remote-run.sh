dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E " error " | sort -u | head
for p in Sim Content Server; do dotnet test Tests/Relay.$p.Tests --no-build --nologo 2>&1 | grep -vE "^\s*$|Starting|A total|Discover|Determin|VSTest|Test run" | cut -c1-600 | tail -40; done
exit 0
