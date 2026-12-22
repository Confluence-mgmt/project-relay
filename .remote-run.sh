export DOTNET_NOLOGO=1; P=Tests/Relay.Client.Tests; C=Game/Packages/com.relay.client/Runtime/Client
T() { dotnet test $P --logger "console;verbosity=detailed" --filter "$1" 2>&1 | grep -E "error|corrections [0-9]+ in|cost of|REJOIN|DASH|^ *(Failed|Total|Passed:|Failed:)|Assert\.|Expected|Actual" | sort -u | cut -c1-900; }
cp $P/UnitPredictionTests.cs /tmp/U.cs
echo "== new, own tests"; T "FullyQualifiedName~Relay.Client.Tests"
cp review/ReviewTests.cs.txt $P/ReviewTests.cs; echo "== review tests"; T "FullyQualifiedName~ReviewTests"
for v in first wide wild; do cp /tmp/U.cs $P/UnitPredictionTests.cs; python3 review/variants.py $v; echo "== new code, player $v"; T "FullyQualifiedName~No_stutter"; done
rm $P/ReviewTests.cs
sed -i 's/seed <= matches/seed <= matches/' /dev/null 2>/dev/null
mkdir /tmp/new; cp $C/*.cs /tmp/new/; for f in OwnHero OwnHeroRules OwnOrder; do cp review/old/$f.cs.txt $C/$f.cs; done; rm $C/ShownUnits.cs
for v in final first wild; do cp /tmp/U.cs $P/UnitPredictionTests.cs; python3 review/variants.py $v; echo "== OLD code, player $v"; T "FullyQualifiedName~No_stutter"; done
echo "== OLD code, other unit tests"; cp /tmp/U.cs $P/UnitPredictionTests.cs; T "(FullyQualifiedName~UnitPredictionTests&FullyQualifiedName!~No_stutter)|FullyQualifiedName~dash"
exit 0
