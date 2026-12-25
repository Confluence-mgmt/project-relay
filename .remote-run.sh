dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --nologo -v q --filter "FullyQualifiedName~ZReview.Z2" 2>&1 | grep -E "error|Passed!|Failed!"; sort /tmp/zz.txt
