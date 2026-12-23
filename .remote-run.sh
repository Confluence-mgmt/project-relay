#!/usr/bin/env bash
export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
git fetch -q --depth 1 origin bf0435b2520bf8e344e5ce9a31251ef5722b2b01
git worktree add -f /tmp/old bf0435b2520bf8e344e5ce9a31251ef5722b2b01 >/dev/null 2>&1
mkdir -p Tests/Relay.Tools.Tests/Zz /tmp/old/Tests/Relay.Tools.Tests/Zz; cat > Tests/Relay.Tools.Tests/Zz/D.cs <<'XEOF'
using Relay.Sim; using Relay.Tools.Matrix;
namespace Relay.Tools.Tests.Zz { public class ZzDump { [Fact] public void Go() { var names=new HashSet<string>{"jinwoo Q x jinwoo E","jinwoo basic x braum E","jinwoo E x braum E away","jinwoo R x braum E","jinwoo Q x kite E","braum E x braum E","braum E x kite basic","braum E x kite Q","braum E x kite E","braum E x kite R","braum E away x kite E"};
 var o=new List<string>(); foreach(var p in Pairs.List(Roster.All).Where(p=>names.Contains(p.Name))){ var (f,l)=Pairs.Offsets(p); foreach(var s in Scene.All(p.A,p.PressA,p.B,p.PressB)) for(int k=f;k<=l;k++){ var e=Exchange.Play(p.A,p.PressA,p.B,p.PressB,s,k);
  o.Add($"{p.Name} | {s} | {k} | "+string.Join(" ",e.Moments.OrderBy(m=>m.By).Select(m=>$"{m.Tick}:{m.By}{m.Kind}{m.Amount}"))+" | ref "+string.Join(" ",e.Refusals.OrderBy(r=>r.Side))+$" | len {e.Frames[0].Count}"); } }
 System.IO.File.WriteAllLines(Environment.GetEnvironmentVariable("ZZ_OUT")!,o); } } }
XEOF
cp Tests/Relay.Tools.Tests/Zz/D.cs /tmp/old/Tests/Relay.Tools.Tests/Zz/
ZZ_OUT=/tmp/n.txt dotnet test Tests/Relay.Tools.Tests --nologo --filter FullyQualifiedName~ZzDump 2>&1 | grep -E " error |ed!"
cd /tmp/old; ZZ_OUT=/tmp/o.txt dotnet test Tests/Relay.Tools.Tests --nologo --filter FullyQualifiedName~ZzDump 2>&1 | grep -E " error |ed!"
python3 - <<'PY'
from collections import Counter,defaultdict
import re
o=open('/tmp/o.txt').read().split('\n'); n=open('/tmp/n.txt').read().split('\n'); print(len(o),len(n))
c=Counter(); ex=defaultdict(list); kinds=Counter()
for a,b in zip(o,n):
    if a==b: continue
    p=a.split(' | '); q=b.split(' | '); c[p[0]]+=1
    A=set(p[3].split()); B=set(q[3].split()); st=lambda S: sorted(re.sub(r'^\d+:','',x) for x in S)
    k='only when' if st(A-B)==st(B-A) else 'other events'
    if A==B: k='refusals or length'
    kinds[(p[0],k)]+=1
    if len(ex[p[0]])<2: ex[p[0]].append((' | '.join(p[:3]),sorted(A-B),sorted(B-A),p[4:],q[4:]))
print(sum(c.values())); [print(k,v) for k,v in kinds.items()]
for k,v in ex.items():
    for x in v: print(k,x)
PY
