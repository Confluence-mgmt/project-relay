export DOTNET_NOLOGO=1; C=Game/Packages/com.relay.core/Runtime/Sim; K=Game/Packages/com.relay.client/Runtime/Client; G=Game/Assets/Relay/Runtime/Duel
SIM='Tests/Relay.Sim.Tests --filter FullyQualifiedName~OrderTests'; CL='Tests/Relay.Client.Tests --filter FullyQualifiedName~PredictionTests'; UN='Tests/Unity/Relay.Game.CloudTests --filter FullyQualifiedName~MatchWindow|FullyQualifiedName~InputTests'
for p in "$UN"; do dotnet test $p 2>&1 | grep "Passed!\|Failed!\| error "; done
t(){ cp $3 /tmp/clean.cs; sed -i -E "$4" $3; if cmp -s $3 /tmp/clean.cs; then echo "NOTAPPLIED $1"; return; fi; o=$(dotnet test $2 2>&1); if echo "$o" | grep -q 'error CS'; then r=NOTBUILT; elif echo "$o" | grep -q 'Passed!'; then r=SURVIVED; else r=caught; fi; echo "$r | $1 | $(echo "$o" | grep -oE '^  Failed [A-Za-z_.]+|error CS.{70}' | sed 's/.*Tests\.//' | sort -u | head -3 | tr '\n' ' ')"; cp /tmp/clean.cs $3; }
t "always quick" "$UN" $G/DuelScreen.cs 's/Settings.AttackMoveMode == AttackMoveMode.Quick/Settings.AttackMoveMode >= 0/'
t "setting never told" "$UN" $G/DuelScreen.cs 's/^            Session.HitsBack = .*//'
echo END
