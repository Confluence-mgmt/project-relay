python3 - <<'E'
import re,glob
open('Game/Packages/com.relay.core/Runtime/Sim/Mark.cs','w').write('''using System; using System.Collections.Generic; using System.Linq;
namespace Relay.Sim { public static class Mark { public static bool On; static long last; static readonly Dictionary<string,long> sums=new Dictionary<string,long>(4000); static readonly Dictionary<string,int> times=new Dictionary<string,int>(4000);
 public static void Begin(){ On=true; last=GC.GetAllocatedBytesForCurrentThread(); }
 public static void At(string w){ if(!On) return; long now=GC.GetAllocatedBytesForCurrentThread(); if(now!=last){ sums.TryGetValue(w,out long s); sums[w]=s+now-last; times.TryGetValue(w,out int n); times[w]=n+1; } last=GC.GetAllocatedBytesForCurrentThread(); }
 public static string End(int seconds){ On=false; return string.Join("\\n", sums.OrderByDescending(p=>p.Value).Take(110).Select(p=>$"MARK {p.Value} {times[p.Key]} {p.Key}")); } } }''')
files=[p for p in glob.glob('Game/Packages/com.relay.core/Runtime/Sim/**/*.cs',recursive=True) if not re.search(r'/(Bots|Replay|Rooms|Mark|KeptArrays|Items|Specs|Stats|Map|Lanes|Camps|Smith|Economy|Ending|Structures|Gold)',p)]+glob.glob('Game/Packages/com.relay.client/Runtime/Client/*.cs')
for p in files:
    out=[];lines=open(p).read().split('\n')
    for i,l in enumerate(lines):
        out.append(l)
        m=re.match(r'^( {12,})(?!private|public|internal|protected|static|const|return|break|continue|throw|goto|case|default|:|\?|\||&|\+|yield|using)([A-Za-z_(][^/]*);\s*$',l)
        k=i-1
        while k>0 and (not lines[k].strip() or lines[k].strip().startswith('//')): k-=1
        prev=lines[k].strip() if i else ''
        prev=re.sub(r'\s*//.*$','',prev)
        nxt=lines[i+1].strip() if i+1<len(lines) else ''
        if m and '=>' not in prev and '=>' not in l.split('(')[0] and (prev.endswith((';','{','}')) or prev=='') and not nxt.startswith(('else','.','?',':','|','&','while')) and l.count('(')==l.count(')') and l.count('{')==l.count('}') and not re.search(r'\breturn\b|\bbreak\b|\bcontinue\b|\bthrow\b',l):
            out.append(f'{m.group(1)}Relay.Sim.Mark.At("{p.split("/")[-1]}:{i+1}");')
    open(p,'w').write('\n'.join(out))
p='Tests/Relay.Client.Tests/QuietGuessTests.cs'; s=open(p).read()
s=s.replace('string.Join(",", kinds), hasUltimates','string.Join(",", kinds), hasUltimates',1)
s=s.replace('before = GC.GetAllocatedBytesForCurrentThread();','{ before = GC.GetAllocatedBytesForCurrentThread(); if (isGuessing) Mark.Begin(); }',1)
s=s.replace('return (GC.GetAllocatedBytesForCurrentThread() - before, client.Own);','long all = GC.GetAllocatedBytesForCurrentThread(); if (isGuessing) System.IO.File.WriteAllText("/tmp/marks.txt", Mark.End(Seconds)); return (all - before, client.Own);')
open(p,'w').write(s)
E
dotnet build Tests/Relay.Client.Tests --nologo -v q -p:TreatWarningsAsErrors=false 2>&1 | grep -E "error" | sort -u | cut -c1-220 | head -20
export DOTNET_JitObjectStackAllocation=0 DOTNET_TieredPGO=0
for f in Jinwoo Braum Kite; do dotnet test Tests/Relay.Client.Tests --no-build --nologo --filter "DisplayName~$f&DisplayName~80" --logger "console;verbosity=detailed" 2>&1 | grep -E "bytes" | head -1; grep -v "ClientState.cs\|MatchClient.cs\|Vec2.cs\|CastState.cs" /tmp/marks.txt | head -40; done
