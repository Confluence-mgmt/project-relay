G=Game/Assets/Relay/Runtime; D=$G/Duel
t(){ dotnet test Tests/Unity/Relay.Game.CloudTests --nologo 2>&1 | grep -E " error |  Failed |Passed!|Failed!" | sed 's/ \[\/.*//' | sort -u | head -8; }
m(){ echo "## $1"; cp "$2" /tmp/k; sed -i "$3" "$2"; cmp -s "$2" /tmp/k && echo NOCHANGE; t; cp /tmp/k "$2"; touch "$2"; }
m "own time freezes" $D/CastBook.cs 's/ownNow = ownClock.Now;/ownNow = own.Tick;/'
m "server time freezes" $D/PictureClock.cs 's/: Now + seconds \* Simulation.TicksPerSecond/: Now/'
m "NEXT always" $D/WaitingSkill.cs 's/ \&\& IsKept(slot, newest, own)//'
m "kit option not passed on" $D/DuelScreen.cs 's/DuelRules.Of(options.IsPractice)/DuelRules.Of(false)/'
m "aim from the snapshot" $D/DuelInput.cs 's/client.Own?.Position ?? me.Position/me.Position/'
m "second step is the first" $D/CastBook.cs 's/SameTicks = 8/SameTicks = 12/'
m "dash by the others clock" $G/Draw/DuelPainter.cs 's/cast.IsOwn ? time : shown, time/shown, time/'
m "windup of a hidden hero stays" $D/CastBook.cs '/windups.RemoveAll(w => newest.Tick > w.StartTick/d'
m "faults not shown" $D/DuelText.cs 's/{last}{faults}/{last}/'
m "LocalNet in release" Game/Assets/Relay/LocalNet/Relay.Game.LocalNet.asmdef 's/"RELAY_DEV"//'
m "asmdef without InputSystem" $G/Relay.Game.asmdef 's/"Unity.InputSystem"/"Unity.TextMeshPro"/'
m "newer PowerShell" scripts/package-win.ps1 '$a $x = $null ?? 1'
echo "## BootScene.View renamed"; cp $G/Boot/BootScene.cs /tmp/k; sed -i 's/public RelayCamera View/public RelayCamera Eye/' $G/Boot/BootScene.cs
dotnet build Tests/Unity/Relay.Game.Editor --nologo -v quiet 2>&1 | grep " error " | sed 's/ \[\/.*//' | sort -u; cp /tmp/k $G/Boot/BootScene.cs
echo "## parser ran"; pwsh -v
