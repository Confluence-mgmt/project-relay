cat > /tmp/m.py <<'P'
import subprocess,re
R='Game/Packages/com.relay.client/Runtime/Rooms/'
C='RoomClient.cs'
M=[
('new id for each try',C,'_line.AskAsync(next.Path, next.Body,','_line.AskAsync(next.Path, next is RoomPress && next.Tries > 0 ? System.Text.Encoding.UTF8.GetBytes(System.Text.RegularExpressions.Regex.Replace(System.Text.Encoding.UTF8.GetString(next.Body!), "\\"id\\":\\"[^\\"]*", "\\"id\\":\\"" + Guid.NewGuid())) : next.Body,'),
('older picture counts',C,'if (at < _shownMs || at','if (at'),
('new clock not told',C,'(_session, _signedInAt, _pollAt, _tag, _shownMs) = (session, _nowMs, _nowMs, null, -1);','(_session, _signedInAt, _pollAt, _tag) = (session, _nowMs, _nowMs, null);'),
('presses overtake',C,'if (request.IsPress && isPressWaiting) continue;',''),
('press never expires',C,'r.GiveUpAt <= _nowMs)','r.GiveUpAt <= -1)'),
('silence is no loss',C,'else if (call.GiveUpAt <= _nowMs)','else if (call.GiveUpAt <= -1)'),
('no quick question',C,'Abandon(ref _poll);\n                        (_tag, _pollAt) = (null, _nowMs);','_ = 0;'),
('previews pile up',C,'if (isPreview)\n','if (isPreview && _nowMs < 0)\n'),
('forgets quietly',C,'IsForgotten = room == null && (IsForgotten || Room != null) && goodbye == RoomGoodbye.None;',''),
('leaving is forgetting',C,' && goodbye == RoomGoodbye.None;',';'),
('fights for ever',C,'if (_shortSessions >= MostShortSessions)','if (_shortSessions >= 9999)'),
('refused goes on',C,'if (Status == RoomClientStatus.Refused) request.Finish(Problem);\n            else _requests','_requests'),
('starting is an answer','RoomPress.cs','case "Starting": return false;','case "Starting": return true;'),
('any match will do','RoomPress.cs','if (answer.MatchId("matchId") != MatchId) throw new FormatException();',''),
('numbers as names','JsonNode.cs',' && value.ToString() == text',''),
('session unchecked',C,'if (!Hex.IsSecret(session)) throw new FormatException();',''),
('exception text in the fault','RoomLine.cs','catch (Exception e) { return Answer.None($"{what}: {e.GetType().Name}"); }','catch (Exception e) { return Answer.None($"{what}: {e.GetType().Name} {e.Message}"); }'),
('proof text in the fault','RoomLine.cs','the proof: {e.GetType().Name}','the proof: {e.Message}'),
('open line','RoomLine.cs','!(service.Scheme == Uri.UriSchemeHttp && service.IsLoopback)','service.Scheme != Uri.UriSchemeHttp'),
('time before the first update',C,'request.GiveUpAt ??= _nowMs + request.LifeMs;','request.GiveUpAt ??= request.LifeMs;'),
('clock not carried on',C,'(_serviceMs + _nowMs - _heardAt)','_nowMs'),
('ending not told',C,'names) = (room, goodbye, isEnding, names);','names) = (room, goodbye, false, names);'),
('three at once',C,'if (_hand == null && Next()','if (Next()'),
('six seats unchecked',C,'if (seats.Length != SeatCount || seats.Where((s, i) => s.Seat != i).Any()) throw new FormatException();',''),
('busy is an end',C,'case 429: request.NotBefore = _nowMs + BusyPauseMs; break;',''),
('second token kept','../Client/MatchClient.cs','_token = default; // good for one time only',''),
('token not sent','../Client/MatchClient.cs','_matchId, _token, _playerName','_matchId, SeatToken.For(_wantedSeat), _playerName'),
]
def t():
    p=subprocess.run('timeout 420 dotnet test Tests/Relay.Client.Tests --nologo -v q --filter "FullyQualifiedName~Client.Tests.Rooms"',shell=True,capture_output=True,text=True)
    o=p.stdout+p.stderr
    if ': error' in o: return 'BUILD '+re.search(r'error .*',o).group(0)[:140]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(sorted(set(re.findall(r'\.(\w+)(?:\([^)]*\))? \[FAIL\]',o))))
import sys
print('base',t(),flush=True)
for n,f,a,b in M[int(sys.argv[1])::2]:
    f=R+f; s=open(f).read()
    if s.count(a)<1: print(n,'NOT FOUND'); continue
    open(f,'w').write(s.replace(a,b)); print(n,'->',t(),flush=True); open(f,'w').write(s)
P
python3 /tmp/m.py 1
