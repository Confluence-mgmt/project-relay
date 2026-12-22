export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
which dotnet || export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
for p in ${P:-Sim Client Server Protocol Content Tools Architecture}; do echo "== $p"; dotnet test Tests/Relay.$p.Tests 2>&1 | grep -vE "^\s+at (System|Xunit|Interop)|Determining|restored|\.dll$" | tail -150; done
