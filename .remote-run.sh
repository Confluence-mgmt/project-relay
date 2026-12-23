export DOTNET_NOLOGO=1; C=Game/Packages/com.relay.core/Runtime/Sim; K=Game/Packages/com.relay.client/Runtime/Client; G=Game/Assets/Relay/Runtime/Duel
SIM='Tests/Relay.Sim.Tests --filter FullyQualifiedName~OrderTests'; CL='Tests/Relay.Client.Tests --filter FullyQualifiedName~PredictionTests'; UN='Tests/Unity/Relay.Game.CloudTests --filter FullyQualifiedName~MatchWindow|FullyQualifiedName~InputTests'
for p in "$SIM" "$CL" "$UN"; do dotnet test $p 2>&1 | grep "Passed!\|Failed!\| error "; done
t(){ cp $3 /tmp/clean.cs; sed -i -E "$4" $3; if cmp -s $3 /tmp/clean.cs; then echo "NOTAPPLIED $1"; return; fi; o=$(dotnet test $2 2>&1); if echo "$o" | grep -q 'error CS'; then r=NOTBUILT; elif echo "$o" | grep -q 'Passed!'; then r=SURVIVED; else r=caught; fi; echo "$r | $1 | $(echo "$o" | grep -oE '^  Failed [A-Za-z_.]+|error CS.{70}' | sed 's/.*Tests\.//' | sort -u | head -3 | tr '\n' ' ')"; cp /tmp/clean.cs $3; }
T=$C/Combat/Targets.cs; B=$C/Combat/CombatStage.cs
t "click takes the blow" "$SIM" $T 's/hero.Windup is AttackWindup windup \&\&/hero.Windup is AttackWindup windup \&\& windup.StartTick < 0 \&\&/'
t "stop does not end it" "$SIM" $B 's/isNew \&\& hero.Order != OrderKind.AttackMove \|\| //'
t "client reads it as a stop" "$CL" $K/OwnHero.cs 's/ \&\& order.Verb != Verb.AttackMove\) Read/) Read/'
t "setting replaces an order" "$CL" $K/MatchClient.cs 's/ \&\& verb != Verb.HitBack;/;/'
t "picked one lost out of sight" "$CL" $K/OwnHero.cs 's/else if \(own.Order == OrderKind.Attack\) hero.Order = OrderKind.AttackMove;/else if (own.Tick0 == 0) { }/;s/own.Tick0 == 0/own.AttackReadyTick < 0/'
t "no shift" "$UN" $G/DuelInput.cs 's/pressed.RightClick \&\& pressed.HasShift/pressed.RightClick \&\& !pressed.HasShift/'
t "small map walks" "$UN" Game/Assets/Relay/Runtime/Match/MatchView.cs 's/if \(pressed.AttackMove\) pressed.MarchTo = place;/if (false) { }/'
echo END
