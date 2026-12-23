cat > /tmp/m.py <<'P'
import subprocess,re
P='Game/Packages/com.relay.steam/Runtime/Steam/';D='Server/Relay.Steam/'
M=[
('waits without Steam for ever',D+'SteamIdentity.cs','if (request.GiveUpAt <= now) request','if (request.GiveUpAt < 0) request'),
('another one may answer',P+'SteamChannel.cs',' || change.Other != Other',''),
('empty is fine',P+'SteamChannel.cs','message.Payload.Length == 0 || ',''),
('no cap on the unread',P+'SteamChannel.cs','Read(MostAtOnce, MostUnread);','Read(MostAtOnce, int.MaxValue);'),
('bad ones do not count',P+'SteamChannel.cs','for (int i = 0; i < most && _unread','for (int i = 0; _unread'),
('uptime',D+'SteamIdentity.cs','(long)_time.GetElapsedTime(_began).TotalMilliseconds','_time.GetTimestamp() * 1000 / _time.TimestampFrequency'),
('incoming forgotten',D+'SteamIdentity.cs','            while (_incoming.TryDequeue(out var one)) _waiting.Add(one);\n            foreach (var request in _waiting.Concat(_asked.Values)) request.Answer.TrySetException(why());','            foreach (var request in _waiting.Concat(_asked.Values)) request.Answer.TrySetException(why());'),
('after dispose',D+'SteamIdentity.cs','if (_stop.IsCancellationRequested) request','if (_count < 0) request'),
('broken never ended',D+'SteamIdentity.cs','try { _tickets.End(steamId); }','try { }'),
('number in the output',D+'Trial.cs','"a player is connected over Steam"','$"player {channel.Other} is connected over Steam"'),
]
def t():
    p=subprocess.run('timeout 200 dotnet test Tests/Relay.Steam.Tests --nologo -v q',shell=True,capture_output=True,text=True)
    o=p.stdout+p.stderr
    if ': error' in o: return 'BUILD '+re.search(r'error .*',o).group(0)[:140]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(sorted(set(re.findall(r'\.(\w+)(?:\([^)]*\))? \[FAIL\]',o)))[:3])
print('base',t(),flush=True)
for n,f,a,b in M:
    s=open(f).read()
    if s.count(a)<1: print(n,'NOT FOUND'); continue
    open(f,'w').write(s.replace(a,b,1)); print(n,'->',t(),flush=True); open(f,'w').write(s)
P
python3 /tmp/m.py
