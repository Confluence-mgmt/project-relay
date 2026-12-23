export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~BuyingTests|FullyQualifiedName~WorldState|FullyQualifiedName~StatTable|FullyQualifiedName~LoopOrder" 2>&1 | grep -E "error|^  Failed|^   [A-Za-z(]|Expected|Actual|Failed!|Passed!|cs:line" | grep -v "xUnit\|System\.\|InvokeStub" | cut -c1-260 | awk '!a[$0]++' | head -70
