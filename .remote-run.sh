bash -c "$(cat <<'X'
dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E "error|warn" | sort -u | cut -c1-300 | head -40
dotnet test Relay.slnx --no-build --nologo > /tmp/o.txt 2>&1; grep -E "^(Passed|Failed)!" /tmp/o.txt | cut -c1-200; awk '/^  Failed /{p=12} p-->0' /tmp/o.txt | grep -vE "^ +at (System|Object|Invoke)|RuntimeMethod|^new:" | cut -c1-330 | head -200
X
)"
T="dotnet run --no-build --project Tools/Relay.Tools --"
$T matrix check | grep -v "^new:" | head -70
