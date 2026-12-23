export DOTNET_NOLOGO=1; T=Tests/Unity/Relay.Game.CloudTests; R=Game/Assets/Relay/Runtime; W=$R/Specs/SpecWindow.cs
dotnet test $T --filter "FullyQualifiedName~SpecWindow" 2>&1 | grep "Passed!\|Failed\|error" | head
t(){ cp $2 /tmp/clean.cs; sed -i -E "$3" $2; if cmp -s $2 /tmp/clean.cs; then echo "NOTAPPLIED $1"; return; fi; o=$(dotnet test $T --filter "FullyQualifiedName~SpecWindow" 2>&1); if echo "$o" | grep -q 'error CS'; then r=NOTBUILT; elif echo "$o" | grep -q 'Passed!'; then r=SURVIVED; else r=caught; fi; echo "$r | $1 | $(echo "$o" | grep -oE '^  Failed [A-Za-z_]+|error CS.{60}' | sort -u | head -4 | tr '\n' ' ')"; cp /tmp/clean.cs $2; }
t "keys back without deafness" $W 's/ \|\| specs.AreKeysTaken != wereKeysTaken//'
t "asks after the end" $W 's/IsAsking => !specs.IsOver \&\& /IsAsking => /'
t "drawn on the end" $W 's/if \(specs.IsOver \|\| /if (/'
t "draws in the window scale" $W 's/pen.Resize\(HudPen.FightScaleOf\(view\)\);/pen.Resize(HudPen.ScaleOf(view));/'
t "clicks in the window scale" $W 's/float unit = HudPen.FightScaleOf\(view\);/float unit = HudPen.ScaleOf(view);/'
t "does not give the scale back" $W 's/pen.Resize\(before\);//'
t "big though not readable" $W 's/!isReadable \|\| //'
t "never big at 720" $W 's/ReadableFrom = 0.65f/ReadableFrom = 0.7f/'
t "big beside the table" $W 's/DuelControls.IsTableHeld\(\) \|\| //'
t "names get no more room" $W 's/wide \* Mathf.Max\(1f, SmallestPixels \/ \(how.Size \* unit\)\)/wide * Mathf.Max(1f, 0f * unit)/'
t "name place as before" $W 's/NameWide = 154f/NameWide = 130f/'
t "click goes through the card" $W 's/if \(Pointed != null\) pressed.LeftClick = false;//'
t "every click taken" $W 's/if \(Pointed != null\) pressed.LeftClick = false;/pressed.LeftClick = false;/'
t "forget keeps it open" $W '/public void Forget/,/^        }/s/wasOpen = false;//'
t "marks not on the end" $R/Duel/DuelScreen.cs 's/DuelControls.At\(\), Marks\)/DuelControls.At())/'
t "marks not in the end table" $R/Interface/MatchScreens.cs 's/HeroId, true, marks\)/HeroId, true, null)/'
echo END
