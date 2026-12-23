F=Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs; cp $F /tmp/orig.cs
run(){ cp /tmp/orig.cs $F; sed -i "$2" $F; cmp -s $F /tmp/orig.cs && [ "$1" != base ] && echo "NO CHANGE $1"; (cd R/live; dotnet build -c Release 2>&1 | grep " error " | sort -u | head -3; for l in 3 6 10; do echo "== $1 L$l"; LEVEL=$l dotnet bin/Release/net10.0/live.dll duels 4500 | cut -d: -f2 | tr '\n' ' '; LEVEL=$l dotnet bin/Release/net10.0/live.dll mix 12000; done); }
run JHP30 '/HeroStats Jinwoo/s/88_000, 3_800/88_000, 3_000/'
run JHP22 '/HeroStats Jinwoo/s/88_000, 3_800/88_000, 2_200/'
run JAD2 '/HeroStats Jinwoo/s/10_000, 300)/10_000, 200)/'
run JAD1 '/HeroStats Jinwoo/s/10_000, 300)/10_000, 100)/'
