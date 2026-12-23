dotnet build Tools/Relay.Tools -c Release --nologo -v quiet | grep -E " error "
D="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest dbg"
r(){ echo "== $1"; SK_REGULAR=$2 $D 24 team-regular; SK_BEGINNER=$B SK_REGULAR=$2 $D 40 regular:beginner strong:regular; }
B=24,24,15,130,20,10,8,25,40,0,50,45,150,30,20,20,180
SK_BEGINNER=24,24,15,130,20,10,8,25,40,20,50,45,150,30,20,20,180 $D 24 team-beginner
r p20 18,20,12,110,16,20,6,30,40,20,40,30,90,20,24,20,120
r p40 18,20,12,110,16,20,6,30,40,40,40,30,90,20,24,20,120
r p60 18,20,12,110,16,20,6,30,40,60,40,30,90,20,24,20,120
echo "== strong down"; export SK_REGULAR=18,20,12,110,16,20,6,30,40,40,40,30,90,20,24,20,120
SK_STRONG=12,12,8,50,8,40,3,60,20,100,0,0,0,0,30,0,0 $D 40 strong:regular
SK_STRONG=12,12,8,50,8,40,3,60,20,70,20,15,45,10,28,10,60 $D 40 strong:regular
