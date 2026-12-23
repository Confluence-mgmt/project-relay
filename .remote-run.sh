export OUT=/tmp/w.txt
LEVEL=strong FROM=71000 N=120 dotnet test Tests/Relay.Sim.Tests --filter ZzProbe 2>&1 | grep -E "error|Passed!|Failed"; grep -v GATE /tmp/w.txt; grep GATE /tmp/w.txt | sed 's/.*mode/mode/' | sort | uniq -c
