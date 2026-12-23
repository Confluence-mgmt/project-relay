dotnet build Tests/Relay.Sim.Tests --nologo 2>&1 | grep -E "error|Elapsed" | sort -u
for i in 1 2 3; do (while [ ! -f /tmp/stop ]; do :; done) & done
F="FullyQualifiedName~ProbeTests|FullyQualifiedName~Fast_enough|FullyQualifiedName~BlocksTests|FullyQualifiedName~AbilityDefTests"
go() { export WHAT=$1; shift; for i in $(seq $N); do env "$@" dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "$F" 2>&1 | grep -E "bytes for" ; done; }
N=10; go plain A=1
N=4; go no-tiering DOTNET_TieredCompilation=0; go no-pgo DOTNET_TieredPGO=0; go no-concurrent-gc DOTNET_gcConcurrent=0
touch /tmp/stop; cut -c1-700 /tmp/probe.txt
