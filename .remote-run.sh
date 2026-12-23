dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E " error " | sort -u | head
dotnet test Relay.slnx --no-build --nologo 2>&1 | grep -E "\[FAIL\]|Expected|Actual|Failure|cs:line|squares|^(Passed|Failed)!"
exit 0
