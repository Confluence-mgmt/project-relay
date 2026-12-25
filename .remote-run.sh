dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E "error|warn" | sort -u | cut -c1-300 | head -60
dotnet test Relay.slnx --no-build --nologo > /tmp/o.txt 2>&1; grep -E "^(Passed|Failed)!" /tmp/o.txt | cut -c1-200; awk '/^  Failed /{p=14} p-->0' /tmp/o.txt | grep -vE "^ +at (System|Object|Invoke)|RuntimeMethod" | cut -c1-330 | head -260
