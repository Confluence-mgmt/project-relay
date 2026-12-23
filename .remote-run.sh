python3 - <<'P'
import re
p='Tests/Unity/Relay.Game.CloudTests/ResultScreenTests.cs'
s=open(p).read()
s=s.replace('''            Measure(true);
            long without =''','''            Measure(true); Measure(false);
            Meter.On = true; Engine.Frame(); Meter.On = false;
            TestContext.Progress.WriteLine("PROBE " + string.Join("\\nPROBE ", Meter.Lines));
            long without =''',1)
open(p,'w').write(s)
open('Game/Packages/com.relay.core/Runtime/Sim/Meter.cs','w').write('''namespace Relay.Game { public static class Meter { public static bool On; static long last; public static System.Collections.Generic.List<string> Lines = new System.Collections.Generic.List<string>(4096);
public static void M(string at) { if (!On) return; long now = System.GC.GetAllocatedBytesForCurrentThread(); if (now != last) Lines.Add(at + " " + (now - last)); last = System.GC.GetAllocatedBytesForCurrentThread(); } } }''')
R='Game/Assets/Relay/Runtime/'
import glob
for f in [x for x in glob.glob(R+'**/*.cs',recursive=True)+glob.glob('Game/Packages/com.relay.client/**/*.cs',recursive=True)+glob.glob('Tests/Unity/StandIns/Unity.InputSystem/*.cs')+['Game/Packages/com.relay.core/Runtime/Sim/World/HeroState.cs']]:
    n=f.split('/')[-1]
    if n in ('Meter.cs','Look.cs','MatchText.cs') or '/Heroes/' in f: continue
    t=open(f).read().split('\n'); out=[]
    for i,l in enumerate(t):
        out.append(l)
        # only whole statements at block level inside methods, whose next line is no else
        if re.match(r'^ {12,16}[A-Za-z_].*;\s*(//.*)?$',l) and not re.match(r'^\s*(return|break|continue|throw|using|case|goto|get|set|for|if|while|foreach|else|do|private|public|const|bool Tell)',l) and i+1<len(t) and not re.match(r'^\s*(else|\||\&|\?|:|while)',t[i+1]) and re.match(r'.*[;{}]\s*(//.*)?$|^\s*(//.*)?$',t[i-1]):
            out.append(f'Relay.Game.Meter.M("{n}:{i+1}");')
    open(f,'w').write('\n'.join(out))
P
dotnet build Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -E "error|Elapsed" | sort -u | head -8
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --filter "FullyQualifiedName~Tab_makes" --logger "console;verbosity=normal" > o.txt 2>&1; grep PROBE o.txt; tail -5 o.txt
