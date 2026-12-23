dotnet build Tools/Relay.Tools -c Release --nologo -v quiet | grep -E " error "
D="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest dbg"
export SK_BEGINNER=22,23,14,125,19,12,7,27,40,5,48,40,130,28,23,20,160,20
$D 40 team-beginner alone-beginner
r(){ echo "== $1"; SK_REGULAR=$2 $D 60 regular:regular regular:beginner;  SK_REGULAR=$2 $D 32 team-regular;  SK_REGULAR=$2 $D 60 strong:regular; }
export SK_STRONG=15,16,10,80,12,30,4,40,35,15,30,20,60,12,28,10,75,100
r r70 20,20,12,110,16,20,6,30,40,10,40,30,90,20,24,20,120,70
r r85 20,20,12,110,16,20,6,30,40,10,40,30,90,20,24,20,120,85
r r70w 21,21,13,115,17,17,6,29,40,8,42,33,100,22,24,20,130,70
