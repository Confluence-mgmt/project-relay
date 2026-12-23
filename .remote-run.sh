f() { dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~A_recall_|FullyQualifiedName~A_perfect_block_drops|FullyQualifiedName~right_after_the_window" 2>&1 | grep -E "error CS|\[FAIL\]|Passed!|Failed!| of [0-9]|Expected|Actual" | awk '!s[$0]++'; }
echo == old; f
python3 - <<'P'
f='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; s=open(f).read()
a="""                _kept = null;
                return;
"""
assert s.count(a)==1
s=s.replace(a,"""                if (order.Verb != Verb.Recall || Told.RecallStartTick >= readFrom) _kept = null;
                return;
""")
open(f,'w').write(s)
P
echo == fixed; f
sed -i 's/? KeptCasts.WhyNoLonger(snapshot.Tick, through, held, stunned, disabled, state)/? (stunned > through ? CastRefusalReason.Disabled : (CastRefusalReason?)null)/' Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs; echo == no-drop; f
git checkout -q Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs; sed -i 's/Math.Min(passed, LongestFrame)/passed/' Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs; echo == nocap; f
