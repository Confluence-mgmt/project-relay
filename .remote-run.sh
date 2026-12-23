export DOTNET_NOLOGO=1; T=Tests/Unity/Relay.Game.CloudTests; nproc
cat > $T/ZzJump.cs <<'C'
using System; using System.Collections.Generic; using System.Linq; using System.Threading; using NUnit.Framework;
namespace Relay.Game.Tests { public class ZzJump {
 static object keep; static volatile bool stop;
 [Test] public void Jump(){ int jumps=0,rounds=0; var sizes=new List<long>(64); sizes.Clear(); stop=false; int g2=GC.CollectionCount(2);
  var held=new object[200000]; for(int i=0;i<held.Length;i++) held[i]=new byte[100];
  var other=new Thread(()=>{ while(!stop){ GC.Collect(2,GCCollectionMode.Optimized,false,false); GC.Collect(2,GCCollectionMode.Forced,false,false); Thread.Sleep(1);} }); other.Start();
  var end=DateTime.UtcNow.AddSeconds(20); var most=new long[2000];
  while(DateTime.UtcNow<end&&rounds<2000){ keep=new byte[64]; long b=GC.GetAllocatedBytesForCurrentThread(); Thread.SpinWait(200000); long d=GC.GetAllocatedBytesForCurrentThread()-b; most[rounds++]=d; if(d!=0)jumps++; }
  stop=true; other.Join(); GC.KeepAlive(held);
  Console.Error.WriteLine($"JUMP mode={System.Runtime.GCSettings.LatencyMode} rounds={rounds} jumps={jumps} background-and-full={GC.CollectionCount(2)-g2} background={GC.GetGCMemoryInfo(GCKind.Background).Index} sizes={string.Join(",",most.Where(x=>x!=0).Take(12))}");
  System.IO.File.AppendAllText("/tmp/jump.txt",$"mode={System.Runtime.GCSettings.LatencyMode} waiting rounds={rounds} jumps={jumps} gen2={GC.CollectionCount(2)-g2} lastBackground={GC.GetGCMemoryInfo(GCKind.Background).Index} sizes={string.Join(",",most.Where(x=>x!=0).Take(12))}\n"); }
}}
C
for v in new old; do [ $v = old ] && sed -i '/<ConcurrentGarbageCollection>/d' $T/*.csproj; dotnet build $T 2>&1 | grep -E "error|Warn|Elapsed" | head -4; for i in 1 2 3; do dotnet test $T --no-build --filter "FullyQualifiedName~ZzJump" 2>&1 | grep -E "Passed!|Failed" ; done; echo "== $v"; cat /tmp/jump.txt; rm /tmp/jump.txt; done
git checkout -q -- $T; rm $T/ZzJump.cs
D=Game/Assets/Relay/Runtime/Duel/DuelScreen.cs
for n in 72 24; do sed -i -E "s/^( *)private void Follow\(\)/\1private static byte[] junk;\n\1private void Follow()/; 0,/ClientState state = Session.Client.State;/ s//if (Session.Own.Effects.Count == 2) junk = new byte[$n];\n            ClientState state = Session.Client.State;/" $D
git diff $D | grep '^[+]'; for i in 1 2 3; do dotnet test $T -p:TreatWarningsAsErrors=false --filter "FullyQualifiedName~A_full_screen_makes" 2>&1 | grep -E "error|Passed!|Failed!|bytes, and"|sort -u|head -4; done; git checkout -q -- $D; done
