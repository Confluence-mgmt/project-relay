dotnet build Relay.slnx --nologo -v quiet 2>&1 | grep -E "error|Warn|Err" | sed 's/ \[\/.*//' | sort -u | head -40
dotnet test Tests/Unity/Relay.Game.CloudTests --nologo 2>&1 | grep -vE "^\s+at (System|NUnit|InvokeStub)|Determining|restored" | tail -120
