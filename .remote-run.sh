cat > /tmp/m.py <<'P'
import subprocess,re
R='Game/Packages/com.relay.client/Runtime/Rooms/'
C='RoomClient.cs'
M=[
('reader errors go through','JsonNode.cs','catch (Exception) { throw','catch (Exception e) when (e is XmlException || e is FormatException) { throw'),
('any time will do','JsonNode.cs','value >= 0 && value <= LatestMs','value == value'),
('negative times','JsonNode.cs','value >= 0 && value','value'),
('previews from one',C,'Math.Max(_previews + 1, ServiceNowMs)','_previews + 1'),
('restart is another window',C,'if (_shownMs < 0 && at + ClockSlackMs < ServiceNowMs) _shortSessions = 0;',''),
('always a restart',C,'if (_shownMs < 0 && at + ClockSlackMs < ServiceNowMs)','if (_shownMs < 0)'),
('garbage',C,'for (int i = _requests.Count - 1','_requests.ToArray(); for (int i = _requests.Count - 1'),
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
