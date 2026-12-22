dotnet build Relay.slnx --nologo -v quiet 2>&1 | grep -E " error |Error" | sort -u | head -20
dotnet test Relay.slnx --no-build --nologo 2>&1 | grep -E "\[FAIL\]|Expected|Actual|hidden [0-9]|Flag \{| dashes,|Failure|cs:line|^(Passed|Failed)!" | cut -c1-900 
