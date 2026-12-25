python3 - <<'E'
P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'
s=open(P+'SnapshotPool.cs').read(); a='if (snapshot.LeaveTo(this)) _free.Enqueue(snapshot);'; assert a in s
open(P+'SnapshotPool.cs','w').write(s.replace(a,'if (snapshot.LeaveTo(this)) snapshot.Poison();'))
s=open(P+'SnapshotMessage.cs').read(); a='        internal SnapshotMessage TakenFrom('
open(P+'SnapshotMessage.cs','w').write(s.replace(a,'        internal void Poison() { Tick = BaseTick = LastSequence = -777; _heroes.Clear(); _gone.Clear(); _ramparts.Clear(); Own = null; Match = null; Smith = null; _keptMatch?.Fill(-777, default, new CampTimerSnapshot[0], new HeroReturn[0]); _change = null; }\n\n'+a,1))
E
for t in Tests/Relay.Client.Tests Tests/Relay.Server.Tests Tests/Relay.Tools.Tests Tests/Relay.Load.Tests Tests/Relay.Service.Tests Tests/Unity/Relay.Game.CloudTests; do echo "== $t"; timeout 420 dotnet test $t --nologo 2>&1 | grep -E "error CS|^ +Failed |Passed!|Failed!" | sort -u | cut -c1-200 | head -20; done
