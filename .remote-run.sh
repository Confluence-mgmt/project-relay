cat > /tmp/zt.py <<'P'
f='Tests/Relay.Client.Tests/PredictionTests.cs'; s=open(f).read()
i=s.index("        /// <summary>It goes out when its tick begins here, like")
s=s[:i]+'''        [Fact]
        public void ZSweep()
        {
            foreach (bool low in new[]{true,false}) foreach (int uneven in new[] { 20, 30, 40, 50, 60 }) { int n=0, ok=0;
                for (int rtt=30; rtt<=140; rtt+=10) for (int later=0; later<35; later+=5) { var server=Beside(rtt,5,later);
                    for (int i=0;i<24;i++) { server.RoundTripMs = rtt + ((i%2==1)==low ? uneven : 0); server.Client.Stop(); server.Run(Pause(i)); }
                    server.RoundTripMs = rtt + (low ? 0 : uneven); n++; if (IsOnTime(server,AbilitySlot.E)) ok++; }
                Console.WriteLine($"TR press {(low?"quick":"slow")} uneven {uneven}: {ok} of {n}"); }
        }

'''+s[i:]
open(f,'w').write(s)
P
python3 /tmp/zt.py; K=Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs
T() { echo "== $1"; dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZSweep" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error" | awk '!s[$0]++'; }
T now; sed -i 's/ + UnevenTicks)/)/' $K; T noslack
