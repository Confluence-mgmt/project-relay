dotnet build Tests/Relay.Sim.Tests --nologo 2>&1 | grep -E "error|Elapsed" | sort -u
go() { export WHAT=$1; shift; for i in $(seq $N); do env "$@" dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~ProbeTests" >/dev/null 2>&1; done; }
N=5; go gc NOISE=g; go jit NOISE=j; go both NOISE=gj; N=3; go gc-notconcurrent NOISE=g DOTNET_gcConcurrent=0; go gc-notiering NOISE=g DOTNET_TieredCompilation=0
cut -c1-900 /tmp/probe.txt
