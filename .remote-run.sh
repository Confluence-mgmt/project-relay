export DOTNET_NOLOGO=1; T=Tests/Unity/Relay.Game.CloudTests; S=Game/Assets/Relay/Runtime/Settings
dotnet test $T --filter "FullyQualifiedName~ZzProbe" 2>&1 | grep -E "error|Failed|Passed!|Exception|  at Relay" | sort -u | cut -c1-240 | head; cat /tmp/zz.txt; rm $T/Settings/ZzProbe.cs
cp -r $S /tmp/S
t(){ sed -i -E "$3" $S/$2; if cmp -s $S/$2 /tmp/S/$2; then echo "NOTAPPLIED $1"; return; fi; o=$(dotnet test $T --filter "FullyQualifiedName~Settings" 2>&1); echo "$(echo "$o" | grep -qE '^Passed!' && echo SURVIVED || echo caught) $1 $(echo "$o" | grep -oE 'error CS.{70}' | head -1)"; cp /tmp/S/$2 $S/$2; }
t "no flush to the disk" SettingsFile.cs 's/stream.Flush\(true\);/stream.Flush();/'
t "old before new in load" SettingsFile.cs 's/New, Name, Old \}/New, Old, Name }/'
t "name before new in load" SettingsFile.cs 's/New, Name, Old \}/Name, New, Old }/'
t "access denied stops the game" SettingsFile.cs 's/ \|\| problem is UnauthorizedAccessException//'
t "zeros count as whole" SettingsText.cs "s/ && text.IndexOf\('.0'\) < 0//"
t "newer version number lost" SettingsText.cs 's/Math.Max\(Version, settings.FileVersion\)/Version/'
t "missing keys taken from others" SettingsText.cs 's/action.Action, place\), out _\);/action.Action, place), out _, ClashAnswer.Swap);/'
t "swap loses the old key" KeySet.cs 's/keys\[there\] = keys\[here\];/keys[there] = GameKey.None;/'
t "key without focus" KeyReader.cs 's/pressed\[i\] \|= down \&\& hasFocus/pressed[i] |= down/'
t "held without focus" KeyReader.cs 's/held\[i\] \|= isDown \&\& hasFocus/held[i] |= isDown/'
t "no key asks the last one" KeyReader.cs 's/place < KeySet.Places; place\+\+\)$/place < 1; place++)/'
t "escape taken as key" SettingsWindow.cs 's/if \(pressed.Escape \|\| pressed.Click\)/if (pressed.Click)/'
t "no save on close" SettingsWindow.cs '0,/dragged = null;/! {0,/SaveNow\(\);/ s/SaveNow\(\);//}'
t "deutan red as usual" TeamColours.cs 's/new Color\(1f, 0.65f, 0.60f\)/Palette.Red/'
t "saves while dragging" SettingsWindow.cs 's/dragged == null \&\& now/now/'
t "display name ignored" KeyReader.cs 's/string.IsNullOrWhiteSpace\(name\)/true/'
