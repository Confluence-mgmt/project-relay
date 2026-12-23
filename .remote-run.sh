export ZZOUT=/tmp/zz.txt; dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~Zz" 2>&1 | grep -E 'error|Passed!|Failed' | head; grep -vE "mash False|^edge" /tmp/zz.txt
