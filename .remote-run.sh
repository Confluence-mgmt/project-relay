export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
one(){ # name dir port env...
 n=$1; d=$2; p=$3; shift 3
 env "$@" dotnet $d/Relay.Server.dll --port $p --map full --bots $SK --ticks $TK > /tmp/$n.s 2>&1 & s=$!
 until grep -q "listening" /tmp/$n.s; do kill -0 $s || break; sleep .2; done; sleep 2
 dotnet $d/TickProbe.dll $p 400 > /tmp/$n.c 2>&1; wait $s; echo "=== $n"; grep -E "warm-up|timing|^tick|over 8|rror|xception" /tmp/$n.s | head -25; cat /tmp/$n.c; }
dotnet build Tools/TickProbe -c Debug -o /tmp/dbg --nologo -v quiet -p:TreatWarningsAsErrors=false -clp:ErrorsOnly
dotnet build Tools/TickProbe -c Debug -o /tmp/opt --nologo -v quiet -p:Optimize=true -p:TreatWarningsAsErrors=false -clp:ErrorsOnly
SK=regular TK=5400
one debug1 /tmp/dbg 47701 A=1
one debug2 /tmp/dbg 47702 A=1
one optimized /tmp/opt 47703 A=1
one simwarm /tmp/dbg 47704 REV_WARM=sim REV_TICKS=1800
one hostwarm300 /tmp/dbg 47705 REV_WARM=host REV_TICKS=300
one hostwarm1800 /tmp/dbg 47706 REV_WARM=host REV_TICKS=1800
nproc
