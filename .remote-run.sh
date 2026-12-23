python3 - <<'P'
p='Tests/Unity/Relay.Game.CloudTests/ResultScreenTests.cs'
s=open(p).read()
s=s.replace('''            Measure(true);
            long without =''','''            Measure(true); Measure(false);
            var ses = screen.Session; var own = ses.Client.Own; var news = ses.Client.State.Newest;
            void Cost(string what, Action act) { act(); act(); long b = GC.GetAllocatedBytesForCurrentThread(); act(); TestContext.Progress.WriteLine($"PROBE {what} {GC.GetAllocatedBytesForCurrentThread() - b}"); }
            Cost("nothing", () => { });
            Cost("Windup", () => { var w = own.Windup; });
            Cost("Cast", () => { var w = own.Cast; });
            Cost("Tick", () => { var w = own.Tick; });
            Cost("Position", () => { var w = own.Position; });
            Cost("FollowOwn", () => ses.Casts.FollowOwn(1, own, 0.01));
            Cost("FollowOwn null", () => ses.Casts.FollowOwn(1, null, 0.01));
            Cost("CastsUpdate", () => ses.Casts.Update(news, 200));
            Cost("OwnRead", () => ses.Own.Read(news, 1, 200));
            Cost("Session", () => ses.Update((long)(Engine.Seconds * 1000)));
            Cost("Client", () => ses.Client.Update((long)(Engine.Seconds * 1000)));
            Cost("HeroId", () => { var x = ses.Client.HeroId; });
            Cost("Waiting", () => ses.Waiting.Update(news, 1, 1));
            Cost("Drawn", () => DrawnHeroes.At(ses.Client, ses.Clock, new System.Collections.Generic.List<HeroPose>(8)));
            Cost("Read", () => DuelControls.Read(Camera.main));
            Cost("Main", () => { var x = Camera.main; });
            Cost("Frame", () => Engine.Frame());
            long without =''',1)
open(p,'w').write(s)
P
dotnet build Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -E "error|Elapsed" | sort -u | head -20
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o.txt 2>&1; grep PROBE o.txt; tail -5 o.txt
