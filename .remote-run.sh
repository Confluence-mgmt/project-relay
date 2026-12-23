C=Game/Packages/com.relay.core/Runtime/Sim
rm -f Tests/Relay.Sim.Tests/Items/ProbeTests.cs Tests/Relay.Server.Tests/ProbeTests.cs
git checkout -q HEAD~0 2>/dev/null
SIM='Tests/Relay.Sim.Tests --filter BuyingTests|ShopTests|BotShoppingTests|LoopOrderTests|SimulationTests'
M(){ n="$1"; f="$2"; cp "$f" /tmp/k; python3 - "$f" "$3" "$4" <<'P' || { echo "== $n: TEXT NOT FOUND"; return; }
import sys
f,a,b=sys.argv[1:]; s=open(f).read()
if a not in s: sys.exit(1)
open(f,'w').write(s.replace(a,b,1))
P
echo "== $n"; shift 4
dotnet test "$@" 2>&1 | grep -E "^\s+Failed |error CS|Passed!|Failed!" | sort -u | head -8; cp /tmp/k "$f"; }
F='BuyingTests|BotShoppingTests|LoopOrderTests|SimulationTests|HeroStateTests|WorldState'
S="Tests/Relay.Sim.Tests --filter $F"
E=$C/Loop/Stages/Economy/EconomyStage.cs
M "baseline" $E "bool isOver = " "bool isOver = " Tests/Relay.Sim.Tests --filter "$F"
M "always open" $E "bool isOpen = IsShopOpen(hero, tick);" "bool isOpen = IsShopOpen(hero, tick) || order.Seat >= 0;" Tests/Relay.Sim.Tests --filter "$F"
M "undo never ends in Settle" $E "if (isOver) hero.Bag.EndUndo();" "if (isOver && hero.Seat > 9) hero.Bag.EndUndo();" Tests/Relay.Sim.Tests --filter "$F"
M "undo survives return" $E "hero.Bag.EndUndo(); // before" "// before" Tests/Relay.Sim.Tests --filter "$F"
M "refusal not noted" $E "if (refusal != ShopRefusal.None) tick" "if (refusal == ShopRefusal.NothingToUndo) tick" Tests/Relay.Sim.Tests --filter "$F"
M "not recorded" $C/Replay/ReplayRecorder.cs "foreach (var accepted in tick.ShopCommands) _commands.Add(new ReplayCommand(_tick, accepted));" "" Tests/Relay.Sim.Tests --filter "$F"
M "bag not in checksum" $C/World/HeroState.cs "Bag.WriteTo(hasher);" "" Tests/Relay.Sim.Tests --filter "$F|Checksum|Clone"
M "bag shared by copy" $C/World/HeroState.cs "clone.Bag = Bag.Clone();" "" Tests/Relay.Sim.Tests --filter "$F|Checksum|Clone"
M "health on every buy" $C/World/HeroState.cs "(Hp, HighestMaxHp) = StatFormulas.HealthAfterChange(Hp, HighestMaxHp, MaxHp);
            return refusal;" "{ int more = MaxHp - HighestMaxHp; HighestMaxHp = MaxHp; Hp = Hp == 0 ? 0 : Math.Min(MaxHp, Hp + Math.Max(0, more)); }
            return refusal;" Tests/Relay.Sim.Tests --filter "$F"
V="FullyQualifiedName~Relay.Server.Tests"
M "enemy items live" Server/Relay.Server/ScoreSheet.cs "hero.IsAlive && view.Sees(hero.EntityId)" "hero.Seat >= 0" Tests/Relay.Server.Tests --filter "$V"
M "dead ones seen" Server/Relay.Server/ScoreSheet.cs "hero.IsAlive && view.Sees(hero.EntityId)" "view.Sees(hero.EntityId)" Tests/Relay.Server.Tests --filter "$V"
M "refusal not told" Server/Relay.Server/MatchHost.cs "foreach (var refusal in tick.ShopRefusals) TellRefused(refusal.Seat, refusal.Sequence, OrderRefusedMessage.ReasonOf(refusal.Reason));" "" Tests/Relay.Server.Tests --filter "$V"
M "bag of another" Server/Relay.Server/TeamView.cs "BagSnapshot.From(world.Heroes[seat].Bag)" "BagSnapshot.From(world.Heroes[(seat + 3) % 6].Bag)" Tests/Relay.Server.Tests --filter "$V"
M "client ignores bag" Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs "hero.Carry(new HeroBag(bag.Slots, bag.SpentGold));" "" Tests/Relay.Client.Tests
true
