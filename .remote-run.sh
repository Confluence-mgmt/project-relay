python3 - <<'P'
p='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'
s=open(p).read()
a='''                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;'''
assert s.count(a)==1
s=s.replace(a,'''                var each = new long[40]; var clock = new double[40]; int g = GC.CollectionCount(0); long b0;
                for (int i = 0; i < 40; i++) { b0 = GC.GetAllocatedBytesForCurrentThread(); Engine.Frame(); each[i] = GC.GetAllocatedBytesForCurrentThread() - b0; clock[i] = screen.Session.Clock.Now; }
                long sum = each.Sum();
                if (sum > 0) TestContext.Progress.WriteLine($"PROBE stun {isStunned} newest {screen.Session.Client.State.Newest.Tick} gcs {GC.CollectionCount(0)-g}: {string.Join(" ", each)} clock {clock[0]:F2}..{clock[39]:F2}");
                return sum / 40;''')
s=s.replace('''        [Test]
        public void A_full_screen_makes_nothing_new()''','''        [Test, Repeat(1)]
        public void A_full_screen_makes_nothing_new()''')
open(p,'w').write(s)
P
dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | tail -3
one() { dotnet test Tests/Unity/Relay.Game.CloudTests --no-build $2 $3 --logger "console;verbosity=normal" > o$1.txt 2>&1; grep -hE "PROBE|bytes, and|     Passed|     Failed" o$1.txt | sort | uniq -c; }
echo "== as the check does"
dotnet test Relay.slnx --no-build --nologo --logger "console;verbosity=normal" > a.txt 2>&1; grep -E "PROBE|bytes, and|PROBE2" a.txt | cut -c1-600
echo "== six at once"
for r in 1 2 3 4 5; do for i in 1 2 3 4 5 6; do one $r$i & done; wait; done
