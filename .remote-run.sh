export F="FullyQualifiedName~Camps."
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
for p in ${P:-Sim}; do timeout 900 dotnet test Tests/Relay.$p.Tests ${F:+--filter "$F"} --blame-hang-timeout 4m 2>&1 | grep -vE "^\s+at (System|Xunit|Interop)|Determ|Restored|warn|dll$" | cut -c1-420 | tail -${N:-200}; done
