dotnet test Tests/Relay.Sim.Tests > o.txt 2>&1; echo "code $?"; grep -n "error\|Failed\|Assert\|Expected\|Actual\|cs:line" o.txt | cut -c1-260 | head -110
