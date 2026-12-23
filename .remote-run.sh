export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
R=Server/Relay.Rooms/Room.cs; B=Server/Relay.Rooms/RoomBook.cs
f() { dotnet build Tests/Relay.Rooms.Tests --nologo -v quiet 2>&1 | grep " error " | sort -u | head -3; timeout 90 dotnet test Tests/Relay.Rooms.Tests --no-build --nologo $F 2>&1 | grep -E "\[FAIL\]|^(Passed|Failed)!" | sed 's/.*RoomTests\./  /'; }
echo "### as it is"; f
m() { cp $2 /tmp/x; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); assert a in s,a; open(p,'w').write(s.replace(a,b,1))
P
echo "### $1"; f; cp /tmp/x $2; }
m "previews seen by the other side" $R "ChangedFor(SideOf(mine));" "Changed();"
m "both sides merged while picking" $R "if (Phase == RoomPhase.Picking)
            {
                _revision[0]++;
                _revision[1]++;
            }" "if (Phase == RoomPhase.Picking) _revision[0] = _revision[1] = Math.Max(_revision[0], _revision[1]) + 1;"
m "compared with the higher one" $R "request.Expects > current" "request.Expects > Math.Max(_revision[0], _revision[1])"
m "end of the picks tells the count" $R "_revision[0] = _revision[1] = _phaseSince + PickRevisions - 1;" "_revision[0] = _revision[1] = Math.Max(_revision[0], _revision[1]);"
m "kicked can come back" $R "if (_takenOut.Contains(player)) return RoomOutcome.LeaderSaidNo;" ""
m "hopping outdates start" $R "=> Math.Max(_peopleSince, _phaseSince)," "=> _revision[0],"
m "no move pause" $R "if (_now < guest.MovesAgainAt) return false;" ""
m "no refused pause" $R "&& _now < until" "&& false"
m "late leave" $R "guest.Since = Changed();" "Changed();"
m "loaded leaves him away" $R "if (again.IsAway) IsBack(again);" ""
m "stranger loaded" $R "if (Find(player) is not Guest again) return false;" "if (Find(player) is not Guest again) return true;"
m "wrong new leader" $R "Guests().MinBy(g => g.Rank), _now" "Guests().LastOrDefault(), _now"
m "leader never passes" $R "if (_leaderPressedAt + _settings.LeaderIdleMs <= _now) PassLeadership();" "if (_leaderPressedAt + _settings.LeaderIdleMs <= _now) LeaderPressed();"
m "older preview wins" $R "if (request.Order <= seat.PreviewOrder) return RoomOutcome.Outdated;" ""
m "bots before people" $R "OrderBy(i => _seats[i].IsBot)" "OrderBy(i => 0)"
m "results wait for ever" $R "else if (Phase == RoomPhase.Results) OpenIfAllStay();" ""
m "wrong seat in the note" $R "_noteSeats = new[] { index };" "_noteSeats = new[] { 0 };"
exit 0
