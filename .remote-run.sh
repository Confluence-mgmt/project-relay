F=Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs; cp $F /tmp/orig.cs
run(){ cp /tmp/orig.cs $F; sed -i "$2" $F; cmp -s $F /tmp/orig.cs && [ "$1" != base ] && echo "NO CHANGE $1"; (cd R/live; dotnet build -c Release 2>&1 | grep " error " | sort -u | head -3; L="dotnet bin/Release/net10.0/live.dll"; for l in 1 3 6 10; do echo "== $1 L$l"; LEVEL=$l $L duels 4500 | cut -d: -f2 | tr '\n' ' '; LEVEL=$l $L mix 24000; done; $L round 120); }
run base 's/a/a/'
run JHP30 '/HeroStats Jinwoo/s/88_000, 3_800/88_000, 3_000/'
