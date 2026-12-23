dotnet build Tools/Relay.Tools -c Release --nologo -v quiet | grep -E " error "
D="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest dbg"
b(){ echo "== $1"; SK_BEGINNER=$2 $D 24 team-beginner; SK_BEGINNER=$2 $D 32 beginner:beginner; }
b b40 24,24,15,130,20,10,8,25,40,5,50,45,150,30,20,20,180,40
b b70 24,24,15,130,20,10,8,25,40,5,50,45,150,30,20,20,180,70
export SK_BEGINNER=24,24,15,130,20,10,8,25,40,5,50,45,150,30,20,20,180,50
r(){ echo "== $1"; SK_REGULAR=$2 $D 24 team-regular alone-regular-jinwoo; SK_REGULAR=$2 $D 40 regular:beginner regular:regular; }
r r60 18,20,12,110,16,20,6,30,40,10,40,30,90,20,24,20,120,60
r r100 18,20,12,110,16,20,6,30,40,10,40,30,90,20,24,20,120,100
export SK_REGULAR=18,20,12,110,16,20,6,30,40,10,40,30,90,20,24,20,120,80
SK_STRONG=18,18,11,90,14,25,5,35,35,20,30,20,75,15,26,15,90,100 $D 40 strong:regular
SK_STRONG=12,16,10,80,12,30,4,40,30,20,20,15,60,10,28,10,60,100 $D 40 strong:regular
