S=Tests/Relay.Server.Tests; U=$(ls -d Tests/Unity/Relay.Game.CloudTests); P=Tests/Relay.Protocol.Tests; C=Tests/Relay.Client.Tests
T() { dotnet test $1 --nologo --filter "$2" --logger "console;verbosity=normal" 2>&1 | grep -E "error CS|^ *(Passed|Failed)|INFO|blue |red |smallest|without the table|x[0-9]+ (tab|end|button)|Expected|But was|Actual|Assert" | sort -u | cut -c1-260 | head -${3:-60}; }
echo "== clean"; T $S "ZReview|ScoresTests|BountySecret"; T $U "ResultScreen|LineUpWindow" 90
M() { echo "== $1"; cp $2 /tmp/keep; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); print("NOT FOUND" if a not in s else "changed"); open(p,'w').write(s.replace(a,b,1))
P
T $5 "$6" 6; cp /tmp/keep $2; }
X=Server/Relay.Server/ScoreSheet.cs; H=Server/Relay.Server/MatchHost.cs
M "foe last hits told" $X 'LineUp.TeamOf(seat) == team ? _lastHits[seat] : (int?)null' '_lastHits[seat]' $S ScoresTests
M "timing leak: both tables new" $H 'if (!now.IsSame(_scoresNow[team])) _scoresNow[team] = now;' 'if (!now.IsSame(_scoresNow[team])) { _scoresNow[0] = _scores.For(Team.Blue); _scoresNow[1] = _scores.For(Team.Red); }' $S ScoresTests
M "table after the result" $H 'if (_hasUnits && TryEncode(_scores.Final(World), out int all)) SendToSeated(ChannelLane.Reliable, all);' '' $S ScoresTests
M "assists as takedowns" $X 'paidFor == said.OtherId ? _assists' 'paidFor == -5 ? _assists' $S ScoresTests
M "two on one tick mixed" $X 'paidFor = said.OtherId;' 'paidFor = paidFor == 0 ? said.OtherId : paidFor;' $S "ScoresTests|FullMatch"
M "client takes one after the final" Game/Packages/com.relay.client/Runtime/Client/ClientState.cs 'if (Seat == null || Scores?.IsFinal == true) return false;' '' $C "ClassName~Client"
M "no forget" Game/Assets/Relay/Runtime/Match/MatchPanel.cs 'Scores.Forget();' '' $U ResultScreen
M "new text each frame" Game/Assets/Relay/Runtime/Match/MatchText.cs 'if (number == key) return text;' '' $U ResultScreen
M "offset not cut" Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs 'if (squared <= (long)HopMm * HopMm) return sum;' 'return sum;' $C PredictionTests
exit 0
