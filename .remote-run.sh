dotnet build -c Release Tests/Relay.Sim.Tests --nologo 2>&1 | grep -E "error|Elapsed" | sort -u
for i in 1 2 3; do (while [ ! -f /tmp/stop ]; do :; done) & done
F="FullyQualifiedName~Fast_enough|FullyQualifiedName~ProbeTests|FullyQualifiedName~Bots|FullyQualifiedName~Replay|FullyQualifiedName~RampartTests"
T0=$SECONDS
run() { echo "== $1" >> /tmp/probe.txt; timeout 100 env $3 dotnet test Tests/Relay.Sim.Tests -c Release --no-build --nologo --logger "console;verbosity=detailed" --filter "$2" > /tmp/r.txt 2>&1
  echo "$1 $((SECONDS-T0))s: $(grep -aE 'Bytes in each' /tmp/r.txt | head -1) $(grep -aoE '(Passed|Failed) Relay.Sim.Tests[A-Za-z.]*(Fast_enough|Old_loop)[^]]*]' /tmp/r.txt | tr '\n' ' ')"; }
O="FullyQualifiedName~Fast_enough|FullyQualifiedName~ProbeTests"
for i in 1 2 3 4 5 6; do run alone-$i "$O" A=1; done
for i in 1 2 3; do run no-tiering-$i "$O" DOTNET_TieredCompilation=0; run no-osr-$i "$O" DOTNET_TC_OnStackReplacement=0; run no-pgo-$i "$O" DOTNET_TieredPGO=0; done
for i in $(seq 20); do [ $((SECONDS-T0)) -gt 420 ] && break; run load-$i "$F" A=1; done
touch /tmp/stop; cut -c1-600 /tmp/probe.txt
