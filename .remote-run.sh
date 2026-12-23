t() { echo "### $1"; dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~PingTests$2" --logger "console;verbosity=detailed" 2>&1 | grep -E "^ +(Passed|Failed) Relay|error CS|Total time| (30|80|140) ms (jin|bra|kit).*guards" | sort -u; }
t "no break"
S=Game/Packages/com.relay.core/Runtime/Sim; B=Tools/Relay.Tools/Ping/PingBot.cs
cp $B /tmp/b; sed -i 's/private int Start => .*/private int Start => _now + 2;/' $B; git diff --stat -- $B; t "the bot guesses 2 ticks, as before T-084" .Within; cp /tmp/b $B
sed -i 's/hit.HitTick - 3/hit.HitTick/' $B; git diff --stat -- $B; t "the bot presses at the last tick" .Within; cp /tmp/b $B
C=$S/Casting/CastingStage.cs; cp $C /tmp/c; sed -i 's/world.Tick + guard.WindowTicks, aim/world.Tick + guard.WindowTicks - 3, aim/' $C; git diff --stat -- $C; t "a guard is open for 3 ticks instead of 6" .Within; cp /tmp/c $C
M=Server/Relay.Server/MatchHost.cs; grep -n "guard" $M | head -3
L=Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs; cp $L /tmp/l; sed -i 's/_roundTrip = ticks > BelievedRoundTrip.*/_roundTrip = 0;/; s/public void HeardAnswer(double lead) => Add(_orders, lead);/public void HeardAnswer(double lead) => Add(_orders, lead - 4);/' $L; git diff --stat -- $L; t "the client runs 4 ticks behind" .Within; cp /tmp/l $L
