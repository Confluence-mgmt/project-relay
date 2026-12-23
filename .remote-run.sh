export PATH="$HOME/.dotnet:$PATH"
cat > /tmp/m.py <<'P'
import subprocess,shutil,tempfile,re,time
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
R="Server/Relay.Rooms/Room.cs"; B="Server/Relay.Rooms/RoomBook.cs"
M=[("base",R,"",""),
("kicked may come back",R,"if (_takenOut.Contains(player)) return RoomOutcome.LeaderSaidNo;",""),
("takeout only if seated",R,"if (_takenOut.Add(gone)) _doorSince","if (Find(gone) != null && _takenOut.Add(gone)) _doorSince"),
("hop outdates start",R,"long since = Changed();\n            foreach (var guest in moved)","long since = PeopleChanged();\n            foreach (var guest in moved)"),
("hop outdates takeout",R,"RoomAction.LetBackIn => _doorSince","RoomAction.LetBackIn => Math.Max(_doorSince, _phaseSince + 99999)"),
("no move pause",R,"if (_now < guest.MovesAgainAt) return false;",""),
("no refusal pause",R,"_now < until || !MayMove(me)","false || !MayMove(me)"),
("late takeout after letback",R,"!_takenOut.Remove(back)) return RoomOutcome.NobodyThere;\n                    _doorSince = Changed();","!_takenOut.Remove(back)) return RoomOutcome.NobodyThere;\n                    Changed();"),
("pick jump leaks",R,"if (Phase == RoomPhase.Picking) _revision[0] = _revision[1] = _phaseSince + PickRevisions - 1;","if (Phase == RoomPhase.Picking) _revision[0] = _revision[1] = _revision.Max();"),
("current max",R,"long current = _revision[(int)SideOf(mine)];","long current = _revision.Max();"),
("lock merges",R,"_revision[0]++;\n                _revision[1]++;","_revision[0] = _revision[1] = _revision.Max() + 1;"),
("join keeps check going",R,"if (Phase == RoomPhase.ReadyCheck) OpenAgain(RoomNote.SomeoneJoined);",""),
("leader never warned",R,"_isLeaderWarned = true;\n                    Changed();","_isLeaderWarned = true;"),
("leader not reset after match",R,"(_pressedAt, _leaderPressedAt, _isLeaderWarned) = (_now, _now, false)","_pressedAt = _now"),
("new leader inherits idle",R,"(_leader, _leaderPressedAt, _isLeaderWarned) = (Guests().MinBy(g => g.Rank), _now, false)","_leader = Guests().MinBy(g => g.Rank)"),
("leader passes to first only",R,"OrderBy(g => g.Rank < _leader!.Rank).ThenBy(g => g.Rank)","OrderBy(g => g.Rank)"),
("taken out shown to all",R,"me == _leader ? _takenOut","true ? _takenOut"),
("rank kept as number",R,"Rank = ++_ranks","Rank = number"),
("since not renewed",R,"guest.Since = Changed();","Changed();"),
("loaded leaves away",R,"if (again.IsAway) IsBack(again);",""),
("preview order kept",R,"if (request.Order <= seat.PreviewOrder) return RoomOutcome.Outdated;",""),
("order not forgotten",R,"(false, false, false, null, -1)","(false, false, false, null, PreviewOrder)"),
("previews push out presses",B,"? visitor.Previews : visitor.Presses).Keep","? visitor.Presses : visitor.Presses).Keep"),
("any press idles",R,"if (outcome == RoomOutcome.Done) _pressedAt = _now;",""),
("new guest does not reset leader",R,"if (Guests().Count() == 2) LeaderPressed();",""),
]
def run(m):
    n,f,a,b=m; d=Path(tempfile.mkdtemp())/"r"; d.mkdir()
    for x in ("Server/Relay.Rooms","Tests/Relay.Rooms.Tests"): shutil.copytree(x,d/x,ignore=shutil.ignore_patterns("bin","obj"))
    for x in Path(".").iterdir():
        if x.is_file() and (x.suffix in(".props",".targets",".json",".config") or x.name==".editorconfig"): shutil.copy(x,d/x.name)
    p=d/f; s=p.read_text()
    if a and a not in s: return n+": NOT APPLIED"
    p.write_text(s.replace(a,b,1) if a else s); t=time.time()
    try: r=subprocess.run(["dotnet","test","Tests/Relay.Rooms.Tests","-p:TreatWarningsAsErrors=false","-p:EnforceCodeStyleInBuild=false","-nodeReuse:false"],cwd=d,capture_output=True,text=True,timeout=400); o=r.stdout+r.stderr
    except subprocess.TimeoutExpired: return n+": RED hang"
    e=re.findall(r"error (CS\w+|xU\w+|NU\w+|MSB\w+)[^\n]{0,120}",o)
    fs=sorted(set(re.findall(r"RoomTests\.(\w+) \[FAIL\]",o))); shutil.rmtree(d,ignore_errors=True)
    return f"{n}: "+("BUILD "+str(e[:2]) if e and not fs else ("RED "+",".join(fs) if fs else ("GREEN" if "Passed!" in o else "?? "+o[-300:])))+f" {time.time()-t:.0f}s"
with ThreadPoolExecutor(4) as e:
    for r in e.map(run,M): print(r,flush=True)
P
python3 /tmp/m.py
