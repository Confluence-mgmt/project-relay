rm -rf R; dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error " | sort -u | head
for i in 1 2; do dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix rehearse | grep "6 heroes"; done; nproc; grep -m1 "model name" /proc/cpuinfo
