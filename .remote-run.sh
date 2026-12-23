U=Tests/Unity/Relay.Game.CloudTests; I=Game/Assets/Relay/Runtime
R() { dotnet test $U --nologo --logger "console;verbosity=normal" 2>&1 | grep -E "error CS|ZZ|^ +Failed [A-Z]|Failed:|Passed:" | sort -u | head -9; }
R
M() { echo "== $1"; cp $2 /tmp/keep; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); print("NOT FOUND" if a not in s else "changed"); open(p,'w').write(s.replace(a,b,1))
P
R | grep -v ZZ; cp /tmp/keep $2; }
M "lane not cleared" $I/Specs/SpecWindow.cs 'pressed.Lane = null;' ''
M "old band" $I/Ramparts/RampartPainter.cs 'reach = 2f * def.HurtsWithinMm / 1000f' 'reach = width + 2f * def.HurtsWithinMm / 1000f'
M "windows get no keys flag" $I/Duel/DuelControls.cs 'HasKeys = true' 'HasKeys = false'
exit 0
