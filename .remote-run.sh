cat > /tmp/m.py <<'P'
import subprocess,re
P='Game/Packages/com.relay.steam/Runtime/Steam/';D='Server/Relay.Steam/'
M=[
('late unreliable counts',P+'SteamChannel.cs','if (message.Number <= _newestUnreliable) continue;',''),
('any size comes in',P+'SteamChannel.cs','message.Payload.Length == 0 || message.Payload.Length > ChannelLimits.MaxBytes(lane)','message.Payload.Length == 0'),
('unsafe is fine',P+'SteamChannel.cs','!change.IsSafe || change.Other != Other','change.Other != Other'),
('close waits for nobody',P+'SteamChannel.cs','_hub.Network.BytesWaiting(Line) == 0 || nowMs >= _closeAt','true'),
('close waits for ever',P+'SteamChannel.cs',' || nowMs >= _closeAt',''),
('last words are lost',P+'SteamChannel.cs','if (State == ChannelState.Open) Read(int.MaxValue);',''),
('line left in Steam',P+'SteamChannel.cs','_hub.Network.Close(Line, isGentle);',''),
('close keeps the unread',P+'SteamChannel.cs','            _unread.Clear();\n            if (State == ChannelState.Connecting)','            if (State == ChannelState.Connecting)'),
('servers come as players',P+'SteamHub.cs','SteamId.IsPlayer(change.Other) && ',''),
('may come ignored',P+'SteamHub.cs','MayCome?.Invoke(change.Other) != false && ',''),
('many of one',P+'SteamHub.cs','< MostOfOne','< 9999'),
('crowd',P+'SteamHub.cs','< MostWaiting','< 9999'),
('gone ones handed out',P+'SteamHub.cs','if (channel.State != Relay.Protocol.ChannelState.Closed) return true;','if (channel.State != (Relay.Protocol.ChannelState)99) return true;'),
('refused stays open',P+'SteamHub.cs','                _network.Close(change.Line, isGentle: false);\n',''),
('old ticket not cancelled',P+'SteamProof.cs','if (_number is uint number) _user.CancelTicket(number);',''),
('any ticket number',P+'SteamProof.cs','if (number != _number || _asked == null) continue;','if (_asked == null) continue;'),
('ticket twice',D+'SteamIdentity.cs','_used.Contains(hash) ? SteamTicketStart.Bad : ',''),
('late word counts',D+'SteamIdentity.cs',' || _resting.ContainsKey(request.SteamId)',''),
('silence is a no',D+'SteamIdentity.cs','late.Answer.TrySetException(new TimeoutException("Steam did not answer."));','late.Answer.TrySetResult(null);'),
('verdict ignored',D+'SteamIdentity.cs','isGood ? new Identity($"steam:{steamId}", request.Name) : null','new Identity($"steam:{steamId}", request.Name)'),
('no end',D+'SteamIdentity.cs','                _tickets.End(steamId);\n',''),
('not logged on asks',D+'SteamIdentity.cs','!_tickets.IsReady || ',''),
('no limit',D+'SteamIdentity.cs','> MostAtOnce','> 9999'),
('server account as player',P+'ISteamNetwork.cs','id >> 32 == PlayerHalf && ',''),
('long tickets',P+'SteamProof.cs','if (text.Length > most * 4 / 3 + 4) return false;',''),
]
def t():
    p=subprocess.run('timeout 200 dotnet test Tests/Relay.Steam.Tests --nologo -v q',shell=True,capture_output=True,text=True)
    o=p.stdout+p.stderr
    if ': error' in o: return 'BUILD '+re.search(r'error .*',o).group(0)[:140]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(sorted(set(re.findall(r'\.(\w+)(?:\([^)]*\))? \[FAIL\]',o)))[:3])
print('base',t(),flush=True)
for n,f,a,b in [m for m in M if m[0] in ('close keeps the unread','gone ones handed out')]:
    s=open(f).read()
    if s.count(a)<1: print(n,'NOT FOUND'); continue
    open(f,'w').write(s.replace(a,b,1)); print(n,'->',t(),flush=True); open(f,'w').write(s)
P
python3 /tmp/m.py
