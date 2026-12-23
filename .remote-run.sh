mkdir -p /tmp/x && cd /tmp/x && cat > x.csproj <<'P'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ConcurrentGarbageCollection>true</ConcurrentGarbageCollection><TieredCompilation>false</TieredCompilation></PropertyGroup></Project>
P
cat > p.cs <<'P'
using System; using System.Threading;
var keep = new object[300000]; for (int i=0;i<keep.Length;i++) keep[i]=new byte[100];
foreach (string mode in new[]{"none","blocking","background","other thread small collect"}) {
 int jumps=0, zero=0; long most=0; string some="";
 for (int turn=0; turn<200; turn++) {
  GC.Collect(); GC.WaitForPendingFinalizers();
  for (int k=0;k<turn%50;k++) keep[k]=new byte[100+turn];
  Thread t=null;
  if (mode=="background") GC.Collect(2, GCCollectionMode.Forced, false);
  if (mode=="other thread small collect") { t=new Thread(()=>{ Thread.Sleep(2); GC.Collect(0);}); t.Start(); }
  int c0=GC.CollectionCount(0);
  long b=GC.GetAllocatedBytesForCurrentThread();
  if (mode=="blocking") GC.Collect();
  for (int i=0;i<400;i++) Thread.SpinWait(2000);
  long d=GC.GetAllocatedBytesForCurrentThread()-b; int c1=GC.CollectionCount(0);
  t?.Join();
  if (d!=0) { jumps++; most=Math.Max(most,d); if (jumps<8) some+=$" {d}B(gcs {c1-c0})"; } else zero++;
 }
 Console.WriteLine($"PROBE {mode}: {jumps} jumps of 200, most {most} B:{some}");
}
GC.KeepAlive(keep);
P
dotnet run -c Release 2>&1 | tail -8
echo "== concurrent off"; DOTNET_gcConcurrent=0 dotnet run -c Release 2>&1 | tail -8
