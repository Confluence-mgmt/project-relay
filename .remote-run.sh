export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -m2 " error "
r(){ echo "$@"; env "$@" dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix rehearse | tail -1; }
r A=1
r DOTNET_gcConcurrent=0
r DOTNET_gcServer=1
r DOTNET_gcConcurrent=0 DOTNET_GCgen0size=0x4000000
r DOTNET_gcConcurrent=0 DOTNET_GCgen0size=0x10000000
r DOTNET_TieredPGO=0
r A=1
