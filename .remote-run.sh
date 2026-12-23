cat > /tmp/zt.py <<'P'
f='Tests/Relay.Client.Tests/PredictionTests.cs'; s=open(f).read()
i=s.index("        /// <summary>It goes out when its tick begins here, like")
s=s[:i]+'''        [Fact]
        public void ZSweep()
        {
            foreach (int hang in new[] { 250, 500, 1000 }) foreach (int run in new[] { 20, 60, 100, 200 }) { int n=0, ok=0, late=0;
                for (int rtt=30; rtt<=140; rtt+=10) for (int later=0; later<35; later+=5) { var server=Known(Beside(rtt,5,later)); server.Hang(hang); server.Run(run); n++;
                    server.Client.Cast(AbilitySlot.E,new Vec2(0,1)); int? here=null; server.Run(600,()=>here??=server.Small.Heroes[0].Cast?.StartTick); int there=server.Events.Single(e=>e.Kind==SimEventKind.CastStarted).Tick; if(here==there) ok++; else if(there>here) late++; }
                Console.WriteLine($"TR hang {hang} run {run}: {ok} of {n}, server late {late}"); }
            foreach (int uneven in new[] { 20, 30, 40, 50, 60 }) { int n=0, ok=0;
                for (int rtt=30; rtt<=140; rtt+=10) for (int later=0; later<35; later+=5) { var server=Beside(rtt,5,later);
                    for (int i=0;i<24;i++) { server.RoundTripMs = rtt + (i*5%7)*uneven/6; server.Client.Stop(); server.Run(Pause(i)); }
                    server.RoundTripMs = rtt + uneven/2; n++; if (IsOnTime(server,AbilitySlot.E)) ok++; }
                Console.WriteLine($"TR uneven {uneven}: {ok} of {n}"); }
        }

'''+s[i:]
open(f,'w').write(s)
P
python3 /tmp/zt.py; K=Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs
T() { echo "== $1"; dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZSweep" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error" | awk '!s[$0]++'; }
cp $K /tmp/k; T now; sed -i 's/Math.Min(passed, LongestFrame)/passed/' $K; T nocap; cp /tmp/k $K; sed -i 's/ + UnevenTicks)/)/' $K; T noslack
