export DOTNET_NOLOGO=1; T='Tests/Relay.Sim.Tests --filter FullyQualifiedName~KiteTests|FullyQualifiedName~A_stun_closes'
K=Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs
dotnet test $T 2>&1 | grep "Passed!\|Failed!\| error "
t(){ cp $K /tmp/c.cs; sed -i -E "$2" $K; if cmp -s $K /tmp/c.cs; then echo "NOTAPPLIED $1"; return; fi; o=$(dotnet test $T 2>&1); if echo "$o" | grep -q 'error CS'; then r=NOTBUILT; elif echo "$o" | grep -q 'Passed!'; then r=SURVIVED; else r=caught; fi; echo "$r | $1 | $(echo "$o" | grep -oE '^  Failed [A-Za-z_.]+' | sed 's/.*Tests\.//' | sort -u | grep -v Random_play_replays | tr '\n' ' ')"; cp /tmp/c.cs $K; }
t "14 ticks" 's/windowTicks: 15/windowTicks: 14/'
t "16 ticks" 's/windowTicks: 15/windowTicks: 16/'
t "only from the front" 's/halfAngleDegrees: 180/halfAngleDegrees: 90/'
t "held, stops every hit" 's/halfAngleDegrees: 180/isHeld: true, halfAngleDegrees: 180/'
t "she may shoot at once" 's/controlTick: 15, walkingBp: 10_000/controlTick: 0/'
t "a tick longer" 's/controlTick: 15/controlTick: 16/'
t "slower steps" 's/walkingBp: 10_000/walkingBp: 8_000/'
t "no speed" 's/bonusBp: 2_500, ticks: 30/bonusBp: 1, ticks: 30/'
t "later hits do half" 's/halfAngleDegrees: 180/isHeld: true, laterTakenBp: 5_000, halfAngleDegrees: 180/'
echo END
