t(){ dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~RefusedPress" --logger "console;verbosity=normal" 2>&1 | grep -E "error|Passed|Failed|match |casts" | cut -c1-420 | head -40; }
echo "FIXED 40"; t
export PRESSES=100; echo "FIXED 100"; t; unset PRESSES
sed -i 's/order.IsRefused = true/order.IsRefused = false/' Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs; echo "WITHOUT THE FIX 40"; t
