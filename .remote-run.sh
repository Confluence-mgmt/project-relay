export DOTNET_CLI_TELEMETRY_OPTOUT=1
t() { timeout 100 dotnet test Tests/Relay.Server.Tests --nologo --filter "FullyQualifiedName~ServerSmith" 2>&1 | grep -E "error|\[FAIL\]|ed!" | sort -u | cut -c1-200; }
echo plain; t
f=Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/SmithSnapshot.cs; cp $f /tmp/k; sed -i 's/r.WaveTick >= tick ?/r.WaveTick >= 0 ?/' $f; echo rams for ever; t; cp /tmp/k $f
f=Server/Relay.Server/TeamView.cs; sed -i 's/++_lastSmithEvent, said/Math.Max(1, _lastSmithEvent), said/' $f; git diff --stat; echo numbers stand still; t
