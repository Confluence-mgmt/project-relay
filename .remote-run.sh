export DOTNET_NOLOGO=1; rm -rf R; T=Tests/Relay.Sim.Tests; S=Game/Packages/com.relay.core/Runtime/Sim
cat > $T/Stats/ZzCrit.cs <<'C'
using Relay.Sim; using System.Text; namespace Relay.Sim.Tests.Stats { public class ZzCrit {
 [Fact] public void P(){ var o=new StringBuilder(); double R(int c,double n)=>100.0*c/n;
  foreach(int ch in new[]{500,1000,2000,2500,3500,5000,10000}){ int n=1_000_000,c=0,run=0,maxgap=0,cc=0,zero=0; var gap=new int[2000]; long owedMax=0; var byMiss=new int[2,40]; bool last=false; var d=new CritDice(); double varsum=0; int w=0,win=0;
   for(int i=0;i<n;i++){ int p=d.ChanceBp(ch); if(p==0)zero++; var r=d.Release(99,2,ch); d=r.Next; bool k=r.IsCrit; owedMax=Math.Max(owedMax,Math.Abs(d.OwedBp)); int m=Math.Min(run,39); byMiss[0,m]++; if(k){byMiss[1,m]++; if(last)cc++; maxgap=Math.Max(maxgap,run); gap[Math.Min(1999,run)]++; run=0; c++; w++;} else run++; last=k; if(i%20==19){varsum+=(w-ch/500.0)*(w-ch/500.0);w=0;win++;} }
   o.AppendLine($"{ch/100}%: crits {R(c,n):0.000}%  crit right after a crit {R(cc,c):0.0}%  longest wait {maxgap}  chance is 0 on {R(zero,n):0}% of hits  max owed {owedMax}  spread in 20 hits {Math.Sqrt(varsum/win):0.00} (plain dice {Math.Sqrt(20*ch/1e4*(1-ch/1e4)):0.00})  P(crit|misses 0,1,2,3,5,8,12)= {string.Join(" ",new[]{0,1,2,3,5,8,12}.Select(m=>byMiss[0,m]==0?"-":$"{R(byMiss[1,m],byMiss[0,m]):0}"))}"); }
  // short matches: 150 hits, all heroes, 4000 seeds
  foreach(int ch in new[]{1000,2500,5000}){ double first=0; long tot=0; int N=4000; for(int s=1;s<=N;s++)for(int h=1;h<=6;h++){var d=new CritDice(); for(int i=0;i<150;i++){var r=d.Release((ulong)s,h,ch);d=r.Next;if(r.IsCrit){tot++;if(i==0)first++;}}} o.AppendLine($"150 hits at {ch/100}%: {100.0*tot/(N*6*150):0.00}%, very first hit {100*first/(N*6):0.0}%"); }
  // buys 10% then 25%, sells and buys again: any gain?
  { long c=0;double want=0; for(int s=1;s<=4000;s++){var d=new CritDice(); var rnd=new Random(s); int ch=0; for(int i=0;i<150;i++){ if(i%10==0)ch=new[]{0,1000,2500,3500}[rnd.Next(4)]; var r=d.Release((ulong)s,1,ch);d=r.Next; want+=ch/1e4; if(r.IsCrit)c++; }} o.AppendLine($"changing chance: crits {c} want {want:0}"); }
  // steering: only spends good chances on the hero, bad ones on a minion
  { long hits=0,cr=0; for(int s=1;s<=4000;s++){var d=new CritDice(); for(int i=0;i<150;i++){ int p=d.ChanceBp(2500); var r=d.Release((ulong)s,1,2500);d=r.Next; if(p>=4000){hits++;if(r.IsCrit)cr++;} } } o.AppendLine($"25%, hits the hero only when owed (5 looks): {100.0*cr/hits:0.0}% crits on {100.0*hits/600000:0}% of his hits"); }
  // one after a long wait: chance after the crit
  { var d=new CritDice(); ulong s=Enumerable.Range(1,3000000).Select(x=>(ulong)x).First(x=>{var q=new CritDice();for(int i=0;i<16;i++){var r=q.Release(x,1,2500);q=r.Next;if(r.IsCrit)return false;}return true;}); for(int i=0;i<16;i++)d=d.Release(s,1,2500).Next; var l=new List<string>(); for(int i=0;i<14;i++){int p=d.ChanceBp(2500);var r=d.Release(s,1,2500);d=r.Next;l.Add(p/100+(r.IsCrit?"*":""));} o.AppendLine("after 16 misses at 25% (star is a crit): "+string.Join(" ",l)); }
  System.IO.File.WriteAllText("/tmp/crit.txt",o.ToString()); } } }
C
cat > $T/Items/ZzShop.cs <<'C'
using Relay.Sim; namespace Relay.Sim.Tests.Items { public class ZzShop {
 static int Worth(HeroBag b)=>b.Slots.Where(s=>s!=ItemId.None).Sum(s=>ItemTable.Of(s).Price);
 [Fact] public void P(){ int bad=0,builds=0,undo=0; long buys=0; for(int g=0;g<4000;g++){ var r=new Random(g); var b=new HeroBag(); int earned=0; long lost=0; var st=new Stack<long>(); int start=500;
   for(int i=0;i<250;i++){ int k=r.Next(100); int pocket=b.PocketGold(earned); int w0=Worth(b);
    if(k<60){ var it=ItemTable.All[r.Next(ItemTable.All.Count)].Id; int price=b.PriceNow(it); var before=b.Slots.ToList(); if(b.Buy(it,earned,true)==ShopRefusal.None){buys++; st.Push(0); if(price<=0)bad++; if(Worth(b)-w0!=price)bad++; var gone=new List<ItemId>(before); foreach(var s in b.Slots)gone.Remove(s); if(before.Count(x=>x!=ItemId.None)-b.Slots.Count(x=>x!=ItemId.None)+1<0)bad++; if(gone.Count(x=>x!=ItemId.None)>0)builds++; } }
    else if(k<72){int sl=r.Next(6); if(b.Sell(sl,true)==ShopRefusal.None){ long l=w0-Worth(b)-(b.PocketGold(earned)-pocket); if(l<=0)bad++; lost+=l; st.Push(l);} }
    else if(k<88){ if(b.Undo(true)==ShopRefusal.None){lost-=st.Pop();undo++;} }
    else if(k<92){b.EndUndo();st.Clear();} else earned+=r.Next(900);
    if(b.PocketGold(earned)<0||b.PocketGold(earned)+Worth(b)+lost!=start+earned)bad++; } }
  System.IO.File.WriteAllText("/tmp/shop.txt",$"shop: buys {buys}, with parts used {builds}, undone {undo}, broken rules {bad}\n"); } } }
C
dotnet test $T --filter "FullyQualifiedName~ZzCrit|FullyQualifiedName~ZzShop" 2>&1 | grep -E "error|^  Failed|Passed!|Failed!" | sort -u | head; cat /tmp/crit.txt /tmp/shop.txt; rm $T/Stats/ZzCrit.cs $T/Items/ZzShop.cs
cp -r $S /tmp/S
t(){ sed -i -E "$3" $S/$2; if cmp -s $S/$2 /tmp/S/$2; then echo "NOTAPPLIED $1"; return; fi; o=$(dotnet test $T -p:TreatWarningsAsErrors=false --filter "FullyQualifiedName~Items|FullyQualifiedName~Stats|FullyQualifiedName~Match|FullyQualifiedName~Specs" 2>&1); echo "$(echo "$o" | grep -q '^Passed!' && echo SURVIVED || echo caught) $1 | $(echo "$o" | grep -oE 'error CS.{70}' | head -1) $(echo "$o" | grep -oE '^  Failed [A-Za-z_.]+' | sed 's/Relay.Sim.Tests.//' | sort -u | head -3 | tr '\n' ' ')"; cp /tmp/S/$2 $S/$2; }
D=Stats/CritDice.cs; B=Items/HeroBag.cs; I=Items/ItemTable.cs; G=Match/GoldRules.cs; Y=Match/BountyRules.cs
t "all heroes same dice" $D 's/\(ulong\)heroId \* 0x9e3779b97f4a7c15UL/0UL/'
t "seed ignored" $D 's/seed \^ 0x63726974UL/0x63726974UL/'
t "number of the basic ignored" $D 's/ \+ \(ulong\)number\)/)/'
t "no smoothing" $D 's/OwedBp \/ PullPart\)/0)/'
t "pull without a cap" $D 's/Math.Min\(critChanceBp, OwedBp \/ PullPart\)/OwedBp \/ PullPart/'
t "crit costs nothing" $D 's/\(isCrit \? StatTable.FullBp : 0\)/(isCrit ? each : 0)/'
t "owed not in the checksum" $D 's/hasher.Add\(OwedBp\);//'
t "thrown not in the checksum" $D 's/hasher.Add\(Thrown\);//'
t "a slot counted twice" $B 's/slot >= 0 \&\& slots.Contains\(slot\)/slot >= 0 \&\& false/'
t "parts of parts not counted" $B 's/foreach \(var part in missing\) Collect.*$//'
t "parts of a part he has counted too" $B 's/if \(slot >= 0\) slots.Add\(slot\);/if (slot >= 0) { slots.Add(slot); missing.Add(part); }/'
t "a sale pays more" $I 's/SaleBp = 7_000/SaleBp = 10_100/'
t "two axes combine for less" $I 's/"Red Axe", 1_100/"Red Axe", 700/'
t "camp without the factor" $G 's/return 90 \* LeagueTenths \/ 10/return 90/'
t "passive off by one" $G 's/inTen % 10 \? 1/inTen % 10 ? 2/'
t "factor 24" $G 's/LeagueTenths = 25/LeagueTenths = 24/'
t "assists paid double" $Y 's/killGold \/ 2\)/killGold)/'
t "one button: old attack damage" $I 's/(Plus\(Lifesteal, 1_000\), Plus\(AttackDamage, )21/\124/; s/20\), Plus\(ArmorPenetration/21), Plus(ArmorPenetration/'
echo END
