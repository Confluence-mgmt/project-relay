python3 - <<'E'
P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'
s=open(P+'SnapshotPool.cs').read(); a='if (snapshot.LeaveTo(this)) _free.Enqueue(snapshot);'; assert a in s
open(P+'SnapshotPool.cs','w').write(s.replace(a,'if (snapshot.LeaveTo(this)) snapshot.Poison();'))
s=open(P+'SnapshotMessage.cs').read(); a='        internal SnapshotMessage TakenFrom('
open(P+'SnapshotMessage.cs','w').write(s.replace(a,'        internal void Poison() { Tick = BaseTick = LastSequence = -777; _heroes.Clear(); _gone.Clear(); _ramparts.Clear(); Own = null; Match = null; Smith = null; _keptMatch?.Fill(-777, default, new CampTimerSnapshot[0], new HeroReturn[0]); _change = null; }\n\n'+a,1))
E
dotnet test Tests/Relay.Tools.Tests --nologo --filter "FullyQualifiedName~DuelReport|FullyQualifiedName~Duel" 2>&1 | grep -E "error CS|Failed|Passed!|Message|Assert|Expected|Actual|   at Relay|Exception|snap" -A3 | cut -c1-260 | head -60
