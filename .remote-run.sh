dotnet test Tests/Relay.Sim.Tests --filter "Specs|Vex|Mira|Random_play|T19" > o.txt 2>&1; echo "code $?"; grep -n "error\|Failed\|Assert\|Expected\|Actual\|left\|line" o.txt | cut -c1-300 | head -80; tail -5 o.txt | cut -c1-300
dotnet test Tests/Relay.Protocol.Tests > o.txt 2>&1; grep -n "error\|Failed\|Expected\|Actual\|line" o.txt | cut -c1-300 | head -20
