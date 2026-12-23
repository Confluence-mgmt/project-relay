cat > Tools/Relay.Tools/Playtest/SwapCommand.cs <<"EOFX"
using System; using System.Linq; using System.Threading.Tasks; using Relay.Sim;
namespace Relay.Tools { public sealed class SwapCommand : ICliCommand { public string Name=>"swap"; public string Help=>""; public int Run(string[] a) {
 Relay.Content.MatchMaps.FullCrossroads.Map.MakeAll();
 foreach (var skill in new[]{BotSkill.Beginner, BotSkill.Strong}) foreach (var h in new[]{HeroSheet.Three("jinwoo,braum,kite")!, HeroSheet.Three("jinwoo,jinwoo,jinwoo")!}) { int same=0, claims=0; Parallel.For(0, 60, i => {
  var x=new BotCrewSheet("a",skill,h); var y=new BotCrewSheet("b",skill,h); var p=WholeMatch.Play((ulong)(190000+i),x,y); var q=WholeMatch.Play((ulong)(190000+i),y,x);
  bool ok = p.Ticks==q.Ticks && p.LastHits.SequenceEqual(q.LastHits.Skip(3).Concat(q.LastHits.Take(3))) && p.Gold[^1].SequenceEqual(q.Gold[^1].Skip(3).Concat(q.Gold[^1].Take(3))) && p.SmithClaims.Select(c=>(c.Tick,1-(int)c.Team)).SequenceEqual(q.SmithClaims.Select(c=>(c.Tick,(int)c.Team)));
  lock(h){ if(ok) same++; claims+=p.SmithClaims.Count; } }); Console.WriteLine($"{skill} {string.Join(",",h.Select(z=>z.Name))}: {same} of 60 are the same match mirrored, {claims} claims"); }
 return 0; } } }
EOFX
dotnet build Tools/Relay.Tools -c Release --nologo -v q 2>&1 | grep -E "error" | sort -u | head -5; dotnet run --no-build -c Release --project Tools/Relay.Tools -- swap; rm Tools/Relay.Tools/Playtest/SwapCommand.cs
P=Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotPlayer.cs; cp $P /tmp/p
t() { cmp -s $P /tmp/p && echo NOCHANGE; dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~Goes_along" 2>&1 | grep -E "error|  Failed |Passed!"|sort -u; cp /tmp/p $P; }
sed -i 's/if (_steppedFrom == me.Place) _side = -_side;//' $P; echo "one side only"; t
sed -i 's/HeldTicks = 24/HeldTicks = 24000/' $P; echo "stands at the wall"; t
