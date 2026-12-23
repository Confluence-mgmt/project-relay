dotnet build Tools/Relay.Tools -c Release --nologo -v quiet | grep -E " error "
D="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest dbg"
t(){ echo "== $1"; SK_BEGINNER=$2 $D 24 team-beginner alone-beginner-jinwoo; }
r(){ echo "== $1"; SK_REGULAR=$2 $D 24 team-regular alone-regular-jinwoo; SK_BEGINNER=$B SK_REGULAR=$2 $D 40 regular:beginner strong:regular; }
# think react gap lh aim guard gerr press misj plans | slip fidget notice hesitate home brave rest
B=24,24,15,130,20,10,8,30,40,0,40,35,120,25,18,30,150
t b1 $B
t b2 24,24,15,130,20,10,8,25,40,0,50,45,150,30,20,20,180
r r1 18,18,12,90,14,25,5,40,30,1,25,20,60,15,28,10,90
r r2 18,16,12,80,12,30,5,45,30,1,30,30,60,10,28,15,90
r r3 18,20,12,110,16,20,6,30,40,1,40,30,90,20,24,20,120
