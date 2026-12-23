dotnet build Tools/Relay.Tools -c Release --nologo -v quiet | grep -E " error "
D="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest dbg"
export SK_STRONG=15,16,10,80,12,30,4,40,35,15,30,20,60,12,28,10,75,100
export SK_REGULAR=20,20,12,110,16,20,6,30,40,10,40,30,90,20,24,20,120,100
$D 60 regular:regular strong:regular; $D 32 team-regular alone-regular-jinwoo
b(){ echo "== $1"; SK_BEGINNER=$2 $D 40 team-beginner; SK_BEGINNER=$2 $D 60 regular:beginner; }
b d1 24,24,15,130,20,10,8,25,40,5,50,45,150,30,20,20,180,0
b d2 24,24,15,130,20,10,8,25,40,5,50,40,140,30,22,20,170,20
b d3 22,23,14,125,19,12,7,27,40,5,48,40,130,28,23,20,160,10
