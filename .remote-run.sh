export DOTNET_NOLOGO=1; T=Tests/Unity/Relay.Game.CloudTests; S=Game/Assets/Relay/Runtime/Settings
dotnet test $T --filter "FullyQualifiedName~ZzProbe" 2>&1 | grep -E "error|Failed|Passed!|Exception|  at Relay" | sort -u | cut -c1-240 | head -12; cat /tmp/zz.txt; rm $T/Settings/ZzProbe.cs
