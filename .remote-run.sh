U=Tests/Unity/Relay.Game.CloudTests; I=Game/Assets/Relay/Runtime
M() { echo "== $1"; cp $2 /tmp/keep; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); print("NOT FOUND" if a not in s else "changed"); open(p,'w').write(s.replace(a,b,1))
P
dotnet test $U --nologo --logger "console;verbosity=normal" 2>&1 | grep -E "error CS|^ +Failed [A-Z]|Failed:|Passed:" | sort -u | head -6; cp /tmp/keep $2; }
M "no line through a held button" $I/Interface/FightConsole.cs 'if (button.IsReady && button.IsHeld && !button.IsMissing) pen.Fill' 'if (false) pen.Fill'
M "windows asked last" $I/Duel/DuelScreen.cs 'for (int i = Windows.Count - 1; i >= 0; i--) Windows[i].Filter(ref pressed, picture);' ''
M "lowest window asked first" $I/Duel/DuelScreen.cs 'for (int i = Windows.Count - 1; i >= 0; i--) Windows[i]' 'for (int i = 0; i < Windows.Count; i++) Windows[i]'
M "effects written each frame" $I/Duel/OwnPanel.cs 'effects.Add(kept.Of(Left(end), word, (tenths, what) => $"{what} {DuelText.WaitOf(tenths)}"));' 'effects.Add($"{word} {DuelText.WaitOf(Left(end))}");'
M "builders line always" $I/Draw/DuelHud.cs 'isTesting && Corrections' 'Corrections'
M "ready flash never" $I/Interface/FightConsole.cs 'if (wasWaiting[slot] && !isWaiting) readyAt[slot] = Time.unscaledTime;' ''
M "charges wrong" $I/Interface/FightConsole.cs 'button.Charges * 100L + button.MaxCharges' 'button.MaxCharges * 100L + button.MaxCharges'
M "console not forgotten" $I/Draw/DuelHud.cs 'Console.Forget();' ''
exit 0
