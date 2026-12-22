set -e
export PATH="$HOME/.dotnet:$PATH"
nproc
dotnet build Tools/Relay.Tools -c Release --nologo -v q | tail -3
time dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match --count 50
