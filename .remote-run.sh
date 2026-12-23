python3 - <<'E'
import re
s='''namespace UnityStandIns { public static class Mark { public static bool On; static long last; static readonly long[] sizes=new long[64]; static readonly string[] where=new string[64]; static int n;
 public static void Begin(){ On=true; n=0; last=System.GC.GetAllocatedBytesForCurrentThread(); }
 public static void At(string w){ if(!On) return; long now=System.GC.GetAllocatedBytesForCurrentThread(); if(now!=last && n<64){ sizes[n]=now-last; where[n++]=w; } last=System.GC.GetAllocatedBytesForCurrentThread(); }
 public static void End(){ On=false; for(int i=0;i<n;i++) System.IO.File.AppendAllText("/tmp/marks.txt", where[i]+" "+sizes[i]+"\\n"); } } }'''
open('Tests/Unity/StandIns/UnityEngine/Mark.cs','w').write(s)
import glob,sys
for p in glob.glob('Game/Assets/Relay/Runtime/Duel/*.cs')+glob.glob('Game/Assets/Relay/Runtime/Match/*.cs')+glob.glob('Game/Assets/Relay/Runtime/Interface/*.cs')+glob.glob('Game/Assets/Relay/Runtime/Draw/*.cs')+['Tests/Unity/StandIns/UnityEngine/Engine.cs']:
    if p.endswith(('DuelPainter.cs','UnitFights.cs')): continue
    out=[];lines=open(p).read().split('\n')
    for i,l in enumerate(lines):
        out.append(l)
        m=re.match(r'^( {12,})(?!return|break|continue|throw|goto|case|default|:|\?|\||&|\+|yield)([A-Za-z_][^/]*);\s*$',l)
        prev=lines[i-1].strip() if i else ''
        nxt=lines[i+1].strip() if i+1<len(lines) else ''
        if m and '=>' not in prev and (prev.endswith((';','{','}')) or prev=='') and not nxt.startswith(('else','.','?',':','|','&','while')) and l.count('(')==l.count(')') and l.count('{')==l.count('}') and not re.search(r'\breturn\b|\bbreak\b|\bcontinue\b|\bthrow\b',l):
            out.append(f'{m.group(1)}UnityStandIns.Mark.At("{p.split("/")[-1]}:{i+1}");')
    open(p,'w').write('\n'.join(out))
p='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'; s=open(p).read()
s=s.replace('for (int i = 0; i < 40; i++) Engine.Frame();\n                return (GC','Mark.Begin(); for (int i = 0; i < 40; i++) { Engine.Frame(); Mark.At("frame end"); }\n                Mark.End();\n                return (GC',1)
open(p,'w').write(s)
E
sed -i 's/TreatWarningsAsErrors>true/TreatWarningsAsErrors>false/' Directory.Build.props
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v q -p:TreatWarningsAsErrors=false 2>&1 | grep -E "error|Error" | sort -u | head -20
touch /tmp/marks.txt
for i in 1 2 3 4 5 6 7 8 9 10; do echo round >> /tmp/marks.txt; DOTNET_TieredPGO=0 dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --nologo 2>&1 | grep -E "bytes|Failed!"; done; cat /tmp/marks.txt
