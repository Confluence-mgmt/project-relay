dotnet build Tools/Relay.Tools -c Release --nologo -v quiet | grep -E " error "
dotnet build Tests/Relay.Sim.Tests -p:Optimize=true --nologo -v quiet | grep -E " error "
D="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest dbg"
T(){ RELAY_MATCHES=$1 dotnet test Tests/Relay.Sim.Tests --no-build --nologo --logger "console;verbosity=detailed" --filter "FullyQualifiedName~BotLevelTests.$2" 2>&1 | grep -E "won|died|beats|stand|minute" | sort -u; }
b(){ echo "== $1"; export SK_BEGINNER=$2; $D 40 team-beginner; T 40 Beginner_can; $D 60 regular:beginner; }
b now 24,24,15,130,20,10,8,25,40,5,50,45,150,30,20,20,180,30
b late15 24,24,15,130,20,10,8,25,40,5,50,45,150,30,20,20,180,15
unset SK_BEGINNER; T 8 Mistakes; $D 60 strong:regular regular:regular
