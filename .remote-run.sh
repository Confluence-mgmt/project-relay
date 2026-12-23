export DOTNET_NOLOGO=1; T=Tests/Unity/Relay.Game.CloudTests; S=Game/Assets/Relay/Runtime/Settings
C=/tmp/clean-settings; cp -r $S $C
dotnet test $T --filter "FullyQualifiedName~Settings" 2>&1 | tail -3
t(){ sed -i -E "$3" $S/$2; if cmp -s $S/$2 $C/$2; then echo "NOTAPPLIED $1"; return; fi; o=$(dotnet test $T --filter "FullyQualifiedName~Settings" 2>&1); echo "$(echo "$o" | grep -q 'Passed!' && echo SURVIVED || echo caught) $1 $(echo "$o" | grep -oE 'error CS.{70}' | head -1) $(echo "$o" | grep -oE '^  Failed [A-Za-z_]+' | head -3 | tr '\n' ' ')"; cp $C/$2 $S/$2; }

t "saves over the unread" SettingsFile.cs 's/if \(unread != null\)$/if (unread == "x")/'
t "clashed line kept" SettingsText.cs 's/ \&\& !hasLost/ \&\& (!hasLost || hasLost)/'
t "no line kept" SettingsText.cs 's/ \&\& !hasLost/ \&\& !hasLost \&\& isKnown/'
echo END
