U=Tests/Unity/Relay.Game.CloudTests; I=Game/Assets/Relay/Runtime
R() { dotnet test $U --nologo --logger "console;verbosity=normal" 2>&1 | grep -E "error CS|^ +Failed [A-Z]|Failed:|Passed:" | sort -u | head -6 | tr '\n' ' '; echo; }
echo "== clean"; R; R
M() { echo "== $1"; cp $2 /tmp/keep; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); print("NOT FOUND" if a not in s else "changed"); open(p,'w').write(s.replace(a,b,1))
P
R; cp /tmp/keep $2; }
M "own team sees the danger too" $I/Ramparts/RampartPainter.cs 'one.Team != mine' 'true'
M "return dangerous for its own team" $I/Smith/SmithPainter.cs 'if (team != mine) Edges' 'Edges'
M "ping without own claim" $I/Smith/ClaimKey.cs '&& smith.ClaimOf(client.HeroId).HasValue' ''
M "key kept after a new match" $I/Match/MatchView.cs 'claimKey.Forget();' ''
M "red claim drawn whole" $I/Smith/SmithPainter.cs 'if (team == Team.Red && k % 3 == 2) continue;' ''
M "tie to an unseen claimer" $I/Smith/SmithPainter.cs '|| hero.Position.Length < 0.1f' ''
M "claim end of a foe told as mine" $I/Match/MatchView.cs '&& said.HeroId == client.HeroId' ''
M "strike never stops at a body" $I/Smith/SmithShow.cs 'if (Strike is SmithWave wave && tick >= wave.LeftOn)' 'if (Strike is SmithWave wave && tick < 0)'
exit 0
