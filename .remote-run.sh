dotnet build Tools/Relay.Tools -c Release --nologo -v quiet | grep -E " error "
D="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest dbg"
export SK_REGULAR=20,20,12,110,16,20,6,30,40,10,40,30,90,20,24,20,120,90
$D 60 regular:regular; $D 32 team-regular
b(){ echo "== $1"; SK_BEGINNER=$2 $D 32 team-beginner; SK_BEGINNER=$2 $D 60 regular:beginner; }
b c1 24,24,15,130,20,10,8,25,40,5,50,40,140,30,22,20,170,20
b c2 21,22,14,120,18,15,7,28,40,5,45,40,120,25,24,20,150,25
b c3 21,22,14,120,18,15,7,28,40,5,45,35,120,25,24,15,150,40
s(){ echo "== $1"; SK_STRONG=$2 $D 60 strong:regular; }
s s1 15,16,10,80,12,30,4,40,35,15,30,20,60,12,28,10,75,100
s s2 15,16,10,80,12,30,4,40,35,20,25,15,60,10,28,10,60,100
