export DOTNET_NOLOGO=1; T=Tests/Unity/Relay.Game.CloudTests; S=Game/Assets/Relay/Runtime/Settings
C=/tmp/clean-settings; cp -r $S $C
dotnet test $T --filter "FullyQualifiedName~Settings" 2>&1 | tail -3
t(){ sed -i -E "$3" $S/$2; if cmp -s $S/$2 $C/$2; then echo "NOTAPPLIED $1"; return; fi; o=$(dotnet test $T --filter "FullyQualifiedName~Settings" 2>&1); echo "$(echo "$o" | grep -q 'Passed!' && echo SURVIVED || echo caught) $1 $(echo "$o" | grep -oE 'error CS.{70}' | head -1) $(echo "$o" | grep -oE '^  Failed [A-Za-z_]+' | head -3 | tr '\n' ' ')"; cp $C/$2 $S/$2; }
echo "--- the reviewer's eight"
t "name before new in load" SettingsFile.cs 's/New, Name, Old \}/Name, New, Old }/'
t "swap loses the old key" KeySet.cs 's/keys\[there\] = keys\[here\];/keys[there] = GameKey.None;/'
t "key without focus" KeyReader.cs 's/pressed\[i\] \|= down \&\& hasFocus/pressed[i] |= down/'
t "second key not read" KeyReader.cs 's/place < KeySet.Places; place\+\+\)$/place < 1; place++)/'
t "missing keys taken from others" SettingsText.cs 's/action.Action, place\), out _\);/action.Action, place), out _, ClashAnswer.Swap);/'
t "deutan red as usual" TeamColours.cs 's/new Color\(1f, 0.65f, 0.60f\)/Palette.Red/'
t "access denied stops the game" SettingsFile.cs 's/ \|\| problem is UnauthorizedAccessException//'
t "escape closes while asking" SettingsWindow.cs 's/if \(pressed.Escape \|\| pressed.Click\)$/if (pressed.Click)/'
echo "--- ours"
t "saved though it failed" SettingsWindow.cs 's/^( +)else Message = NotSaved;/\1else { Message = NotSaved; savedVersion = triedVersion; }/'
t "tries on every frame" SettingsWindow.cs 's/ \&\& triedVersion != Settings.Version//'
t "old message stays" SettingsWindow.cs 's/if \(Message == NotSaved\) Message = null;//'
t "closing frame leaks" SettingsWindow.cs 's/IsShown \|\| closedIn == Time.frameCount/IsShown/'
t "closing what is closed" SettingsWindow.cs 's/if \(IsShown\) closedIn/closedIn/'
t "left over written over" SettingsFile.cs 's/if \(SettingsText.IsWhole\(disk.Read\(New\)\)\) PutInPlace\(\);//'
t "broken left over put in place" SettingsFile.cs 's/if \(SettingsText.IsWhole\(disk.Read\(New\)\)\)/if (disk.Read(New) != null)/'
t "saves over the unread" SettingsFile.cs 's/if \(unread != null\)$/if (false)/'
t "no second try" SettingsFile.cs 's/Tries = 5/Tries = 1/'
t "stays unread for ever" SettingsFile.cs 's/^            unread = null;//'
t "not told" SettingsFile.cs 's/settings.Notes.Add\(NotRead\);//'
t "clashed line kept" SettingsText.cs 's/ \&\& !hasLost//'
t "no line kept" SettingsText.cs 's/if \(!isKnown \&\& !hasLost\)/if (false)/'
t "AltGr is Ctrl" KeyReader.cs 's/return isAltGr \? GameKey.RightAlt : caught/return caught/'
t "Ctrl is AltGr" KeyReader.cs 's/caught == GameKey.LeftCtrl \&\& ButtonOf\(GameKey.RightAlt\) is ButtonControl right \&\& right.wasPressedThisFrame/caught == GameKey.LeftCtrl/'
t "F13 for an action" GameKey.cs 's/key >= GameKey.ScrollLock/key >= GameKey.ScrollLock \&\& key < GameKey.F13/'
echo END
