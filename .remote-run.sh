U=Tests/Unity/Relay.Game.CloudTests; I=Game/Assets/Relay/Runtime
R() { dotnet test $U $1 --nologo --logger "console;verbosity=normal" 2>&1 | grep -E "error CS|^ +Failed [A-Z]|Failed:|Passed:|without the table" | sort -u | head -7 | tr '\n' ' '; echo; }
echo "== clean, eight times, all cores busy"; R
for k in 1 2 3 4 5 6; do (while [ ! -f /tmp/stop ]; do :; done) & done
for i in $(seq 8); do R --no-build; done; touch /tmp/stop
M() { echo "== $1"; cp $2 /tmp/keep; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); print("NOT FOUND" if a not in s else "changed"); open(p,'w').write(s.replace(a,b,1))
P
R; cp /tmp/keep $2; }
M "lowest window first" $I/Duel/DuelScreen.cs 'for (int i = Windows.Count - 1; i >= 0; i--) Windows[i]' 'for (int i = 0; i < Windows.Count; i++) Windows[i]'
M "no flash" $I/Interface/FightConsole.cs 'if (wasWaiting[slot] && !isWaiting) readyAt[slot] = Time.unscaledTime;' ''
M "console not forgotten" $I/Draw/DuelHud.cs 'Console.Forget();' ''
M "old scale in small windows" $I/Draw/HudPen.cs 'FightScaleOf(Camera view) => view.pixelRect.height / 1080f' 'FightScaleOf(Camera view) => Mathf.Max(0.62f, view.pixelRect.height / 1080f)'
M "block holds" $I/Duel/OwnPanel.cs 'ability.Guard?.IsHeld == true ||' ''
exit 0
