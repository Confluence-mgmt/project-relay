C=Game/Packages/com.relay.client/Runtime/Client; export ZZOUT=/tmp/zz.txt
run(){ rm -f $ZZOUT; dotnet test Tests/Relay.Client.Tests --filter "$1" 2>&1 | grep -E 'error|Passed!|Failed' | head -5; cat $ZZOUT; }
echo NEW; run "FullyQualifiedName~Zz"
cp zzold $C/LeadClock.cs; echo ROUND1-CLOCK; run "FullyQualifiedName~ZzLine"
