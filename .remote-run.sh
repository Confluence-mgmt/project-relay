dotnet build Tools/Relay.Tools -c Release --nologo -v quiet | grep -E " error "
D="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest dbg"
b(){ echo "== $1"; export SK_BEGINNER=$2; $D 40 team-beginner;  $D 80 regular:beginner; }
b h60 24,26,17,150,24,8,9,20,40,5,60,60,180,40,15,20,220,60
b h45 24,26,17,150,24,8,9,20,40,5,60,60,180,40,15,20,220,45
export SK_REGULAR=20,20,12,110,16,20,6,30,40,10,40,30,90,20,24,20,120,70
b R70late45 24,24,15,130,20,10,8,25,40,5,50,45,150,30,20,20,180,45
b R70h60 24,26,17,150,24,8,9,20,40,5,60,60,180,40,15,20,220,60
$D 80 regular:regular strong:regular
