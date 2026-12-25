export RELAY_MATCHES=160
dotnet test -c Release Tests/Relay.Tools.Tests --filter "FullyQualifiedName~WholeMatchTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "Passed |Failed |winner|core|blue won|Message|Assert|matches|last hits|error|minutes" | cut -c1-400 | tail -40
