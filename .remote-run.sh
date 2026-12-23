python3 - <<"X"
p='Tests/Unity/Relay.Game.CloudTests/Sound/SoundTests.cs'
s=open(p).read().replace('public class SoundTests','public class ReviewSounds')
i=s.index('        // ---- the own hero ---'); 
s=s[:i]+'''
        static void Jump(double seconds) { var q = typeof(Engine).GetProperty("FrameSeconds"); double old = Engine.FrameSeconds; q.GetSetMethod(true).Invoke(null, new object[] { seconds }); Engine.Frame(); q.GetSetMethod(true).Invoke(null, new object[] { old }); }
        static string Text(double from) => string.Join(" ", AudioSource.Played.Select(p => $"{p.Clip}@{p.At - from:0.00}"));
        static void Out(string t) => System.IO.File.AppendAllText("/tmp/rev.txt", t + "\\n");

        [Test]
        public void A_latency()
        {
            foreach (int seat in new[] { 0, 1, 2 })
            foreach (string key in new[] { "q", "w", "e", "r", "basic" })
            {
                Engine.Clear(); OpenGame();
                var kits = FakeServer.Three().Kits(out _);
                var host = new MatchHost(new MatchSettings { StartPlayers = 1, Heroes = seat == 0 ? Enumerable.Repeat(JinwooKit.Practice, 6).ToArray() : HeroPicks.Of(HeroPicks.Usual) });
                screen.Join(() => { var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 120), 3); host.Add(far); return near; }, seat);
                void Go(int frames) { for (; frames > 0; frames--) { Engine.Frame(); host.Advance((long)(Engine.Seconds * 1000)); } }
                Go(120);
                HeroState me = host.World.Heroes[seat], foe = host.World.Heroes[3 + seat];
                me.RaiseTo(3); foe.RaiseTo(3);
                foe.Position = me.Position + new Vec2(1_500, 0);
                Go(60);
                if (key != "basic") Mouse.current.position.Value = new Vector2(1_200f, 540f);
                AudioSource.Played.Clear();
                double t = Engine.Seconds;
                if (key == "basic") screen.Session.Client.Attack(4 + seat);
                else { var k = key == "q" ? Keyboard.current.qKey : key == "w" ? Keyboard.current.wKey : key == "e" ? Keyboard.current.eKey : Keyboard.current.rKey; k.wasPressedThisFrame = true; }
                Go(100);
                Out($"LATENCY seat {seat} {key}: {Text(t)}");
                Mouse.current.position.Value = default;
            }
        }

        [Test]
        public void B_fog()
        {
            foreach (bool three in new[] { false, true })
            foreach (var slot in new[] { AbilitySlot.Q, AbilitySlot.R })
            {
                AudioSource.Played.Clear();
                Join(three);
                int who = three ? FoeKite : Foe; double t = 0;
                Play(190, tick => { if (tick == 104) { server.Happen(104, 9, who, 0, SimEventKind.CastStarted, (int)slot); t = Engine.Seconds; } },
                    tick => Near().Where(h => tick < 110 || h.EntityId != who).ToArray());
                Out($"FOG {(three ? "kite" : "jinwoo")} {slot}, gone 6 ticks (0.20 s) after the cast began: {Text(t)}");
            }
        }

        [Test]
        public void C_hang()
        {
            Join();
            Play(110);
            AudioSource.Played.Clear();
            for (int i = 0; i < 100; i++) { int tick = 112 + 3 * i; server.Happen(tick, 50 + i, i % 2 == 0 ? Me : Foe, i % 2 == 0 ? Foe : Me, i % 5 == 0 ? SimEventKind.Blocked : SimEventKind.Damage, 50); if (i % 10 == 0) server.Announce(tick, MatchEventKind.GoldEarned, Me, 101, 20); }
            server.Show(412, Near());
            Jump(10);
            Out($"HANG ten seconds, 100 blows heard in one frame: started {AudioSource.Played.Count}: {string.Join(" ", Names())}; still sounding {AudioSource.Played.Select(p => p.Source).Distinct().Count()}");
            for (int i = 0; i < 120; i++) Engine.Frame();
            Out($"  two seconds later in all {AudioSource.Played.Count}");
        }

        [Test]
        public void D_hitch()
        {
            Join();
            Play(110);
            foreach (double hitch in new[] { 0.5, 2.0 })
            {
                AudioSource.Played.Clear();
                double t = Engine.Seconds;
                int at = 110 + (int)(hitch * 100);
                server.Happen(at, 300 + at, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q); server.Show(at + 0, Near());
                Engine.Frame(); 
                for (int i = 0; i < 6; i++) Engine.Frame();
                double before = Engine.Seconds; Jump(hitch);
                Out($"HITCH of {hitch} s 0.1 s after a Q: {Text(t)}  (hang ended at {Engine.Seconds - t:0.00})");
                for (int i = 0; i < 100; i++) Engine.Frame();
                Out($"  then {Text(t)}");
            }
            // the press falls into the long frame itself
            var player = new SoundPlayer(new GameObject("T").transform);
            player.Update(1, Frame); player.Update(1 + Frame, Frame);
            AudioSource.Played.Clear();
            player.Play(Sound.RKick, 0.4); // it is now 1.5, the book speaks before Update
            player.Update(1.5, 0.48);
            Out($"PRESS IN A LONG FRAME: a heel that belongs 0.4 s later sounds at once: {AudioSource.Played.Count == 1}");
            var fresh = new SoundPlayer(new GameObject("T2").transform); fresh.Update(5, Frame); fresh.Play(Sound.RKick, 0.2); int n = 0; double when = 5; AudioSource.Played.Clear();
            while (AudioSource.Played.Count == 0 && n++ < 60) fresh.Update(when += Frame, Frame);
            Out($"USUAL: asked 0.200 s ahead in the frame at {5 + Frame:0.0000}, sounds at {when - 5 - Frame:0.000} after it");
        }

        [Test]
        public void E_refused()
        {
            var host = new MatchHost(new MatchSettings { StartPlayers = 1 });
            screen.Join(() => { var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 120), 3); host.Add(far); return near; }, 0);
            void Go(int frames) { for (; frames > 0; frames--) { Engine.Frame(); host.Advance((long)(Engine.Seconds * 1000)); } }
            Go(180);
            HeroState me = host.World.Heroes[0]; me.RaiseTo(3); Go(40);
            Mouse.current.position.Value = new Vector2(1_200f, 540f);
            AudioSource.Played.Clear(); double t = Engine.Seconds;
            // stunned on the server, and this client does not know it yet
            me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, host.World.Tick + 45) };
            Keyboard.current.rKey.wasPressedThisFrame = true;
            Go(100);
            Out($"REFUSED R (stunned there first): {Text(t)}");
            Mouse.current.position.Value = default;
        }

        [Test]
        public void F_zero()
        {
            Join(); Play(110);
            foreach (SettingId id in new[] { SettingId.Master, SettingId.Effects })
            {
                screen.Settings.Set(id, 0); AudioSource.Played.Clear();
                foreach (Sound x in Enum.GetValues(typeof(Sound))) { screen.Sounds.Click(x); Engine.Frame(); Assert.IsTrue(AudioSource.Played.Where(p => id == SettingId.Master || SoundTable.Sounds[(int)x].Group == SoundGroup.Fight).All(p => p.Source.volume == 0f || SoundTable.Sounds.First(d => p.Clip.StartsWith(d.Name + "_") ).Group != SoundGroup.Fight), x.ToString()); }
                screen.Settings.Set(id, 100);
            }
            Out("ZERO is 0 for every sound");
        }

        [Test]
        public void G_memory()
        {
            Join();
            var player = new SoundPlayer(new GameObject("Test").transform) { Loudness = g => screen.Settings.LoudnessOf(SoundMix.SliderOf(g)) };
            var book = new SoundBook(player);
            server.Match = FakeServer.Units(others: Enumerable.Range(0, 20).Select(i => FakeServer.Minion(101 + i, i % 2 == 0 ? Team.Red : Team.Blue, 500 * i - 4_000, 0)).ToArray());
            Play(130, tick => { if (tick == 104) for (int id = 1; id <= 6; id++) server.Happen(104, 10 + id, id, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q); });
            List<HeroPose> poses = screen.Poses.ToList();
            CombatEventMessage[] blows = Enumerable.Range(1, 6).Select(i => new CombatEventMessage(120, i, 10 + i, i, i % 6 + 1, i % 2 == 0 ? SimEventKind.Damage : SimEventKind.Blocked, 50, SimEventFlags.None)).ToArray();
            double seconds = 0;
            var stage = screen.Bodies.Stage;
            void Draw() { seconds += Frame; foreach (var b in blows) { stage.Hear(b); book.Hear(b); } stage.Follow(poses, screen.Match.Units, screen.Session.Casts, 130, 4); book.Follow(screen.Session, stage, poses, screen.Match, seconds, Frame); }
            for (int i = 0; i < 400; i++) Draw();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) Draw();
            Out($"MEMORY with bodies, units and the sliders, 100 frames: {GC.GetAllocatedBytesForCurrentThread() - before} bytes, cues {stage.Cues.Count}");
        }

        [Test]
        public void H_reconnect()
        {
            // he joins in the middle: heroes blocking, casting, one dead, gates gone
            Join(); 
            server.Match = FakeServer.Units();
            AudioSource.Played.Clear();
            Play(130, heroes: tick => FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 2_000, 0, isBlocking: true), FakeServer.Hero(FoeBraum, 2_000, 2_000, hp: 0)));
            Out($"JOIN IN THE MIDDLE: {string.Join(" ", Names())}");
        }
    }
}
'''
open('Tests/Unity/Relay.Game.CloudTests/Sound/ReviewSounds.cs','w').write(s)
X
dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --filter "FullyQualifiedName~ReviewSounds" 2>&1 | grep -E "error |^  Failed|Message|Expected|But was|Exception|Passed!|Failed!" | sort -u | cut -c1-260 | head -30; cat /tmp/rev.txt | cut -c1-900
pip install -q numpy scipy --break-system-packages; python3 -m unittest discover Tools/sound/tests 2>&1 | tail -4
