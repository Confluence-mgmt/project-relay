cat > /tmp/m.py <<'P'
import subprocess,re
R='Game/Packages/com.relay.client/Runtime/Rooms/'
C='RoomClient.cs'
M=[
('older picture counts',C,'if (at < _shownMs || at','if (at'),
('any match will do','RoomPress.cs','if (answer.MatchId("matchId") != MatchId) throw new FormatException();',''),
('exception text in the fault','RoomLine.cs','catch (Exception e) { return Answer.None($"{what}: {e.GetType().Name}"); }','catch (Exception e) { return Answer.None($"{what}: {e.GetType().Name} {e.Message}"); }'),
('six seats unchecked',C,'if (seats.Length != SeatCount || seats.Where((s, i) => s.Seat != i).Any()) throw new FormatException();',''),
('numbers as names','JsonNode.cs','System.Enum.IsDefined(typeof(T), text) ?','System.Enum.TryParse<T>(text, out _) ?'),
('news win',C,'else if (!isPress) return false;',''),
('press loses',C,'else if (!isPress) return false;','else return false;'),
]
def t():
    p=subprocess.run('timeout 420 dotnet test Tests/Relay.Client.Tests --nologo -v q --filter "FullyQualifiedName~Client.Tests.Rooms"',shell=True,capture_output=True,text=True)
    o=p.stdout+p.stderr
    if ': error' in o: return 'BUILD '+re.search(r'error .*',o).group(0)[:140]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(sorted(set(re.findall(r'\.(\w+)(?:\([^)]*\))? \[FAIL\]',o))))
import sys
print('base',t(),flush=True)
for n,f,a,b in M:
    f=R+f; s=open(f).read()
    if s.count(a)<1: print(n,'NOT FOUND'); continue
    open(f,'w').write(s.replace(a,b)); print(n,'->',t(),flush=True); open(f,'w').write(s)
P
python3 /tmp/m.py
