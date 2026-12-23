python3 - <<"X"
p='Tests/Unity/Relay.Game.CloudTests/Sound/SoundTests.cs'
s=open(p).read().replace('public class SoundTests','public class ReviewSounds')
i=s.index('        // ---- the own hero ---'); 
s=s[:i]+'''
        static void Jump(double seconds) { var q = typeof(Engine).GetProperty("FrameSeconds"); double old = Engine.FrameSeconds; q.GetSetMethod(true).Invoke(null, new object[] { seconds }); Engine.Frame(); q.GetSetMethod(true).Invoke(null, new object[] { old }); }
        static string Text(double from) => string.Join(" ", AudioSource.Played.Select(p => $"{p.Clip}@{p.At - from:0.00}"));
        static void Out(string t) => System.IO.File.AppendAllText("/tmp/rev.txt", t + "\\n");

        [Test]
        public void S_stun()
        {
            foreach (int delay in new[] { 10, 20, 40, 60, 120 })
            foreach (int ticks in new[] { 15, 30, 45 })
            {
                Engine.Clear(); OpenGame();
                var host = new MatchHost(new MatchSettings { StartPlayers = 1 });
                screen.Join(() => { var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: delay), 3); host.Add(far); return near; }, 0);
                void Go(int frames) { for (; frames > 0; frames--) { Engine.Frame(); host.Advance((long)(Engine.Seconds * 1000)); } }
                Go(200);
                AudioSource.Played.Clear(); double t = Engine.Seconds;
                host.World.Heroes[0].Statuses = new[] { new Status(StatusKind.Stun, 4, 0, host.World.Tick + ticks) };
                Go(180);
                Out($"STUN of {ticks} ticks, there and back {2 * delay} ms: {Text(t)}");
            }
        }

        [Test]
        public void S_real_shoulder()
        {
            foreach (int delay in new[] { 10, 20, 40, 60, 120 })
            {
                Engine.Clear(); OpenGame();
                var host = new MatchHost(new MatchSettings { StartPlayers = 2, Heroes = new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero, BraumKit.Hero, JinwooKit.Hero, KiteKit.Hero } });
                screen.Join(() => { var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: delay), 3); host.Add(far); return near; }, 0);
                var (n2, f2) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 10), 4); host.Add(f2);
                var foe = new MatchClient(n2, 1, 3, null, "Foe");
                void Go(int frames) { for (; frames > 0; frames--) { Engine.Frame(); host.Advance((long)(Engine.Seconds * 1000)); foe.Update((long)(Engine.Seconds * 1000)); } }
                Go(200);
                host.World.Heroes[3].Position = host.World.Heroes[0].Position + new Vec2(2_500, 0); Go(60);
                AudioSource.Played.Clear(); double t = Engine.Seconds;
                foe.Cast(AbilitySlot.E, host.World.Heroes[0].Position);
                Go(150);
                Out($"REAL SHOULDER on me, there and back {2 * delay} ms: {Text(t)} ({foe.Status})");
            }
        }
    }
}
'''
open('Tests/Unity/Relay.Game.CloudTests/Sound/ReviewSounds.cs','w').write(s)
X
dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --filter "FullyQualifiedName~ReviewSounds" 2>&1 | grep -E "error |^  Failed|Message|Expected|But was|Exception|Passed!|Failed!" | sort -u | cut -c1-260 | head -30; cat /tmp/rev.txt | cut -c1-900
