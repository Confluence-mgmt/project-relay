export DOTNET_NOLOGO=1
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~AttackReachTests|FullyQualifiedName~Random_play_replays|FullyQualifiedName~SimulationTests|FullyQualifiedName~CastingTests" 2>&1 | grep -vE "^ +at |^$" | cut -c1-600 | tail -60
dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --filter FullyQualifiedName~ZzJungler 2>&1 | grep -E "error|Passed!|Failed" | head -5
grep -v ^ALL /tmp/jungler.txt
echo "camps/min below a quarter:"; grep ^ALL /tmp/jungler.txt | awk '{for(i=4;i<=5;i++){n++;s+=$i;m+=$3; h[int(100*$i/$3/5)*5]++; if($i*4<$3)print "low",$0; if($i<mi||n==1)mi=$i}} END{print n,"junglers, mean",s/n,"per min",s/m,"min",mi; for(k in h)print k/100,h[k]}' | sort -n
echo; echo "== matrix"; dotnet run -c Release --project Tools/Relay.Tools -- matrix check > /tmp/mx; grep -c ^before /tmp/mx; grep -vE "^(before|   now)" /tmp/mx | cut -c1-300
dotnet run -c Release --project Tools/Relay.Tools -- matrix accept | tail -3
echo KNOWN-BEGIN; cat Tools/Relay.Tools/Matrix/known.txt; echo KNOWN-END; git diff --no-color docs/design/MATRIX.md | cut -c1-400
