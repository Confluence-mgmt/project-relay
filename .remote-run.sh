F=Game/Packages/com.relay.core/Runtime/Sim/Stats/StatTable.cs; cp $F /tmp/orig.cs
run(){ cp /tmp/orig.cs $F; sed -i "$2" $F; cmp -s $F /tmp/orig.cs && [ "$1" != base ] && echo "NO CHANGE $1"; (cd R/live; dotnet build -c Release 2>&1 | grep " error " | sort -u | head -3; for l in 3 6 10; do echo "== $1 L$l"; LEVEL=$l dotnet bin/Release/net10.0/live.dll duels 4500 | cut -d: -f2 | tr '\n' ' '; LEVEL=$l dotnet bin/Release/net10.0/live.dll mix 12000; done); }
run KHP43 '/HeroStats Kite/s/83_000, 3_300/83_000, 4_300/'
run KHP870 '/HeroStats Kite/s/83_000, 3_300/87_000, 3_300/'
run JAR05 '/HeroStats Jinwoo/s/2_500, 150/2_500, 50/'
