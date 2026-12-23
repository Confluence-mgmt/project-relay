export PATH=/opt/dotnet:$PATH; rm -rf R
dotnet test Relay.slnx --nologo -p:Optimize=true > /tmp/o.txt 2>&1; grep -E "error|^(Passed|Failed)!" /tmp/o.txt | sort -u | cut -c1-200 | head -40; awk '/^  Failed /{p=14} p-->0' /tmp/o.txt | cut -c1-260 | head -260
