nproc; free -g | sed -n 2p; which dotnet; dotnet --version; time dotnet test Tests/Relay.Sim.Tests --nologo --filter FullyQualifiedName~EndingTests 2>&1 | tail -2
