export PATH="$HOME/.dotnet:$PATH"
cat > /tmp/m.py <<'P'
import subprocess,shutil,tempfile,re,time
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
R="Server/Relay.Rooms/Room.cs"; B="Server/Relay.Rooms/RoomBook.cs"
M=[("base",R,"",""),
("enemy hero shown",R,"isHidden ? null : seat.Hero","seat.Hero"),
("hidden only until lock",R,"bool isHidden = Phase == RoomPhase.Picking && SideOf(i) != side;","bool isHidden = Phase == RoomPhase.Picking && SideOf(i) != side && !seat.HasLocked;"),
("preview bumps both",R,"ChangedFor(SideOf(mine));","Changed();"),
("preview revision to max on lock",R,"if (Phase == RoomPhase.Picking)\n            {","if (false)\n            {"),
("taken checked on both sides",R,"SameSide(seat).Any(i =>","Enumerable.Range(0, SeatCount).Any(i =>"),
("lock clears both sides",R,"foreach (int i in SameSide(seat))\n                if","for (int i = 0; i < SeatCount; i++)\n                if"),
("current = max revision",R,"long current = _revision[(int)SideOf(mine)];","long current = _revision.Max();"),
("timeout longer if enemy previews",R,"_revision[(int)side]++;\n            _changedAt = _now;","_revision[(int)side]++;\n            _endsAt++;\n            _changedAt = _now;"),
("anyone may kick",R,"case RoomAction.AddBot or RoomAction.FillWithBots or RoomAction.ClearSeat or RoomAction.StartCheck when me != _leader:","case RoomAction.AddBot or RoomAction.FillWithBots or RoomAction.StartCheck when me != _leader:"),
("anyone may start",R,"RoomAction.ClearSeat or RoomAction.StartCheck when me != _leader","RoomAction.ClearSeat when me != _leader"),
("leader acts any phase",R,"RoomAction.ClearSeat or RoomAction.StartCheck when !isOpen","RoomAction.StartCheck when !isOpen"),
("swap without asking phase",R,"if (asker == null || !isOpen)","if (asker == null)"),
("swaps survive a move",R,"_swaps.RemoveAll(s => new[] { a.Guest, b.Guest }","if (false) _swaps.RemoveAll(s => new[] { a.Guest, b.Guest }"),
("swaps survive a goodbye",R,"_swaps.RemoveAll(s => s.From == guest || s.To == guest);",""),
("swaps not cleared on phase",R,"_swaps.Clear();",""),
("no lateness",R,"if (request.Expects < since || request.Expects > current) return RoomOutcome.Outdated;",""),
("future expects ok",R," || request.Expects > current",""),
("no dedupe",B,"if (visitor.Requests.TryGetValue(id, out var known)) return","if (visitor.Requests.TryGetValue(id, out var known) && id == Guid.Empty) return"),
("no code tries limit",B,"if (visitor.WrongCodes >= MostWrongCodes) return RoomOutcome.TooManyTries;",""),
("two rooms",B,"return visitor.Room != null && visitor.Room != room ? RoomOutcome.InAnotherRoom : Enter(visitor, room, player);","return Enter(visitor, room, player);"),
("code not resting",B,"&& !(_resting.TryGetValue(made, out long until) && until > _now)",""),
("silence never",R,"if (Phase is RoomPhase.Open or RoomPhase.Results)\n                foreach","if (false)\n                foreach"),
("silence in match",R,"if (Phase is RoomPhase.Open or RoomPhase.Results)\n                foreach (var guest in Guests()) next","if (Phase != RoomPhase.Loading)\n                foreach (var guest in Guests()) next"),
("heard not reset after match",R,"foreach (var guest in Guests()) guest.HeardAt = _now; // nobody had",";// nobody had"),
("heard not reset after void",R,"foreach (var guest in Guests()) guest.HeardAt = _now; // who loads",";// who loads"),
("away guests stay after end",R,"foreach (var guest in Guests().Where(g => g.IsAway).ToArray()) GoodbyeTo(guest, RoomGoodbye.Left);\n            return true;","return true;"),
("away stay after void",R,"foreach (var guest in Guests().Where(g => g.IsAway).ToArray()) GoodbyeTo(guest, RoomGoodbye.Left);\n            if (IsClosed) return;","if (IsClosed) return;"),
("goodbye does not open pick",R,"if (Phase is RoomPhase.ReadyCheck or RoomPhase.Picking or RoomPhase.Loading)\n            {\n                OpenAgain","if (Phase is RoomPhase.ReadyCheck or RoomPhase.Loading)\n            {\n                OpenAgain"),
("results leaver holds",R,"else if (Phase == RoomPhase.Results) OpenIfAllStay();",""),
("hero kept to next",R,"(HasSaidYes, HasLocked, IsLoaded, Hero) = (false, false, false, null)","(HasSaidYes, HasLocked, IsLoaded) = (false, false, false)"),
("yes kept",R,"foreach (var seat in _seats) seat.HasSaidYes = false;",""),
("leader newest",R,"MinBy(g => g.Number)","MaxBy(g => g.Number)"),
("leader not passed",R,"if (_leader == guest) _leader = Guests()","if (_leader == guest && false) _leader = Guests()"),
("late leave",R,"RoomAction.Leave => me.Since","RoomAction.Leave => 0"),
("accept old check",R,"RoomAction.LockHero or RoomAction.PlayAgain => _phaseSince","RoomAction.LockHero or RoomAction.PlayAgain => 0"),
("two of a hero at timeout",R,"if (IsLockedBySide(seat, hero)) return;\n",""),
("match id kept after void",R,"if (Phase != RoomPhase.Results) MatchId = null;",""),
("ended twice differs",R,"return _winner == winner;","return true;"),
("outsider loads",R,"return IsMember(player); // again","return true; // again"),
("join during ready",R,"if (Phase != RoomPhase.Open) return Array.Exists","if (Phase is not (RoomPhase.Open or RoomPhase.ReadyCheck)) return Array.Exists"),
("view note wiped",R,"_noteSeats = new[] { index };",""),
("due uses poll time",R,"_now = Math.Max(_now, at);","_now = Math.Max(_now, nowMs);"),
("bots before people",R,"OrderBy(i => _seats[i].IsBot)","OrderBy(i => !_seats[i].IsBot)"),
("leak real id",R,"seat.Guest?.Number ?? 0","seat.Guest?.Id.Value.Length ?? 0"),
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
