dotnet test Tests/Unity/Relay.Game.CloudTests --nologo 2>&1 | grep -A14 "\[FAIL\]\|^  Failed \|error\|^Passed!\|^Failed!\|minions:" | head -90
dotnet build Relay.slnx --nologo -v q 2>&1 | grep -E "error|warn|Elapsed" | sort -u | head -20
