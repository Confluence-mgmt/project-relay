t(){ dotnet test $1 --filter "$2" 2>&1 | grep -E "error|Passed!|Failed|Assert|Expected|Actual|But was|^ *(blow|Q), [0-9]+| with it" | cut -c1-220 | sort | uniq | head -14; }
S="t Tests/Relay.Sim.Tests FullyQualifiedName~BuyingTests"; V="t Tests/Relay.Server.Tests FullyQualifiedName~ServerSecrecyTests"
E=Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Economy/EconomyStage.cs; W=Server/Relay.Server/TeamView.cs
echo ALL; $S
b(){ echo "BREAK $1"; cp $2 /tmp/k; python3 -c "
import sys; p,a,b=sys.argv[1:]; s=open(p).read(); assert a in s; open(p,'w').write(s.replace(a,b,1))" "$2" "$3" "$4"; $5; cp /tmp/k $2; }
b no-rule-at-all $E "if (hero.Windup.HasValue || hero.Cast.HasValue) hero.Bag.EndUndo();" "" "$S"
b blow-only $E "hero.Windup.HasValue || hero.Cast.HasValue" "hero.Windup.HasValue" "$S"
b cast-only $E "hero.Windup.HasValue || hero.Cast.HasValue" "hero.Cast.HasValue" "$S"
b no-end-at-return $E "hero.Bag.EndUndo(); // before" "// before" "$S"
