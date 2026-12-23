export ZZOUT=/tmp/zz.txt
run(){ rm -f $ZZOUT; dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZzLevel" 2>&1 | grep -E 'error|Passed!|Failed' | head -5; cat $ZZOUT; }
echo HEAD; run; W=$PWD
for s in d8474454de70943cac69d7e913831cb3ffca2949; do git fetch -q --depth 1 origin $s; git worktree add -q /tmp/w FETCH_HEAD; cd /tmp/w; sed 's/, wrong level at the end {wrongLevel}//; s/, wrongLevel = 0//' $W/Tests/Relay.Client.Tests/ZzLevel.cs > Tests/Relay.Client.Tests/ZzLevel.cs; echo "OLD $s"; run; done
