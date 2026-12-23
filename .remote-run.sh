U=Tests/Unity/Relay.Game.CloudTests; I=Game/Assets/Relay/Runtime
dotnet build $U -v q 2>&1 | grep -E " error " | head -3
R() { dotnet test $U --nologo --logger "console;verbosity=normal" 2>&1 | grep -E "error CS|^ +Failed [A-Z]|Failed:|Passed:" | sort -u | head -6 | tr '\n' ' '; echo; }
echo "== clean"; R
M() { echo "== $1"; cp $2 /tmp/keep; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); print("NOT FOUND" if a not in s else "changed"); open(p,'w').write(s.replace(a,b,1))
P
R; cp /tmp/keep $2; }
M "lane not cleared by the spec window" $I/Specs/SpecWindow.cs 'pressed.Lane = null;' ''
M "old band of 2.5 m" $I/Ramparts/RampartPainter.cs 'reach = 2f * def.HurtsWithinMm / 1000f' 'reach = width + 2f * def.HurtsWithinMm / 1000f'
M "foe's broken claim told as mine" $I/Match/MatchView.cs '&& said.HeroId == client.HeroId' ''
M "held F kept for the next match" $I/Match/MatchView.cs 'claimKey.Forget();' ''
M "no side for a person" $I/Smith/SmithBar.cs ': team == Team.Red ? 3_000 : 2_000' ': 0'
M "sides swapped" $I/Smith/SmithBar.cs 'team == Team.Red ? 3_000 : 2_000' 'team == Team.Red ? 2_000 : 3_000'
M "letting go never sent" $I/Smith/ClaimKey.cs 'client.LetGo();' ''
M "road without own claim" $I/Smith/ClaimKey.cs '&& smith.ClaimOf(client.HeroId).HasValue' ''
M "line over the overtime row" $I/Match/MatchView.cs 'isOvertime ? ScoreBar.OvertimeHeight : ScoreBar.Height' 'ScoreBar.Height'
exit 0
