export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
R=Server/Relay.Rooms/Room.cs; B=Server/Relay.Rooms/RoomBook.cs
f() { dotnet build Tests/Relay.Rooms.Tests --nologo -v quiet 2>&1 | grep " error " | sort -u | head -3; dotnet test Tests/Relay.Rooms.Tests --no-build --nologo 2>&1 | grep -E "\[FAIL\]|^(Passed|Failed)!"; }
echo "### as it is"; f
m() { cp $2 /tmp/x; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); assert a in s,a; open(p,'w').write(s.replace(a,b,1))
P
echo "### $1"; f; cp /tmp/x $2; }
m "the other side notices previews" $R "ChangedFor(SideOf(mine));" "Changed();"
m "enemy hero shown" $R "isHidden ? null : seat.Hero" "seat.Hero"
m "repeat not remembered" $B "visitor.Requests.Add(id, (request, outcome));" ""
m "duplicates allowed" $R "if (IsLockedBySide(mine, request.Hero)) return RoomOutcome.HeroIsTaken;" ""
m "no late presses" $R "if (request.Expects < since || request.Expects > current) return RoomOutcome.Outdated;" ""
m "bots take the wish" $R "_seats[i].Hero is string looked) Take(i, looked)" "_seats[i].Hero is string) Take(i, _settings.Heroes[0].Id)"
m "no silence" $R "g.HeardAt + _settings.SilenceMs <= _now" "false"
m "leader stays gone" $R "if (_leader == guest) _leader = Guests().MinBy(g => g.Number);" "if (_leader == guest) _leader = Guests().LastOrDefault();"
m "heroes kept" $R "foreach (var seat in _seats) seat.Forget();
            Enter" "Enter"
m "code not resting" $B "_resting[room.Code] = _now + _settings.CodeRestMs" "_now += 0"
exit 0
