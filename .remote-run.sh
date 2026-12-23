export PATH="$HOME/.dotnet:$PATH"
dotnet test Tests/Relay.Tools.Tests --nologo --filter "FullyQualifiedName~Probe119" --logger "console;verbosity=detailed" 2>&1 | grep -vE "xUnit|VSTest|^\s*$|dll$|->|Restored|Determining" | cut -c1-420 | sort -u | grep -E "error" | head -20
dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter "FullyQualifiedName~Probe119" --logger "console;verbosity=detailed" 2>&1 | grep -vE "xUnit|VSTest|^\s*$|dll$|->" | cut -c1-600
rm Tests/Relay.Tools.Tests/Duel/Probe119.cs
cat > /tmp/m.py <<'P'
import subprocess
H='Server/Relay.Server/MatchHost.cs'
A='if (held != null ? _beat - held.Heard < SilentTicks : BotSeats[seat]) continue;'
M=[('nothing changed','',''),
('nobody lets go','            LetGoForTheLost(arrived);\n',''),
('only for the silent',A,'if (held == null || _beat - held.Heard < SilentTicks) continue;'),
('only for an empty seat',A,'if (held != null || BotSeats[seat]) continue;'),
('for bots too',A,'if (held != null && _beat - held.Heard < SilentTicks) continue;'),
('after 0.2 s','SilentTicks = Simulation.TicksPerSecond / 2','SilentTicks = Simulation.TicksPerSecond / 5'),
('after 1 s','SilentTicks = Simulation.TicksPerSecond / 2','SilentTicks = Simulation.TicksPerSecond'),
('after 3 s','SilentTicks = Simulation.TicksPerSecond / 2','SilentTicks = Simulation.TicksPerSecond * 3'),
('number of the seat stays','new Command(seat, ++_lastSequence[seat], 0, Verb.LetGo','new Command(seat, _lastSequence[seat] + 1, 0, Verb.LetGo'),
('number of the connection stays','if (held != null) held.FirstSequence++;',''),
('never heard','from.Heard = _beat;',''),
('not in the recording: changes the world itself','arrived.Add(new StampedCommand(World.Tick, new Command(seat, ++_lastSequence[seat], 0, Verb.LetGo, EntityIds.None, 0, 0)));','++_lastSequence[seat]; _ghosts.Add(new StampedCommand(World.Tick, new Command(seat, _lastSequence[seat], 0, Verb.LetGo, EntityIds.None, 0, 0)));'),
('stop instead of let go','0, Verb.LetGo, EntityIds.None','0, Verb.Stop, EntityIds.None')]
for name,a,b in M:
    s=open(H).read()
    if a:
        if s.count(a)!=1: print('NOT FOUND',s.count(a),name,flush=True); continue
        t=s.replace(a,b)
        if '_ghosts' in b: t=t.replace('private long? _startMs;','private readonly List<StampedCommand> _ghosts = new List<StampedCommand>(); private long? _startMs;')
        open(H,'w').write(t)
    out=[]
    for t,f in (('Tools','LostClaimTests'),('Server','ServerSmithTests')):
        r=subprocess.run(f'dotnet test Tests/Relay.{t}.Tests --nologo --filter "FullyQualifiedName~{f}"',shell=True,capture_output=True,text=True).stdout
        fails=sorted({l.split('.')[-1].split(' [')[0] for l in r.splitlines() if l.strip().startswith('Failed Relay')})
        out.append(f'{f}: '+('BUILD ERROR' if 'error CS' in r else 'failed '+', '.join(fails) if 'Failed!' in r else 'green' if 'Passed!' in r else 'nothing ran'))
    print('##',name,'|',' | '.join(out),flush=True)
    open(H,'w').write(s)
P
python3 /tmp/m.py
