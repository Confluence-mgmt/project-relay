import re,subprocess
p='Tests/Unity/Relay.Game.CloudTests/Sound/SoundTests.cs'
base=open(p).read()
i=base.index('        // ---- the own hero ---')
def body(f):
    t=open(f).read(); a=t.index("s=s[:i]+'''")+len("s=s[:i]+'''"); b=t.rindex("'''"); return t[a:b].replace('\\\\n','\\n')
new='''
        HeroState Real(int delay, int seat = 0) { host = null; Engine.Clear(); OpenGame(); JoinReal(delay, seat == 9 ? JinwooKit.Hero : KiteKit.Hero, BraumKit.Hero, JinwooKit.Hero, BraumKit.Hero, JinwooKit.Hero, KiteKit.Hero); AudioSource.Played.Clear(); return host.World.Heroes[0]; }
        static void W() => Keyboard.current.wKey.wasPressedThisFrame = true;

        [Test]
        public void N1_turn()
        {
            foreach (int gap in new[] { 1, 3, 6, 12, 25 }) { Real(120); double t = Engine.Seconds; W(); Go(gap); W(); Go(80); Out($"TURN twice, {gap} frames apart: {Text(t)}"); }
            { var me = Real(120); double t = Engine.Seconds; Mouse.current.position.Value = new Vector2(1_200f, 540f); Keyboard.current.qKey.wasPressedThisFrame = true; Go(6); W(); Go(100); Out($"Q, then TURN 0.1 s later: {Text(t)}"); Mouse.current.position.Value = default; }
            { var me = Real(120); double t = Engine.Seconds; me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, host.World.Tick + 30) }; W(); Go(100); Out($"TURN, stunned on the server first: {Text(t)}"); }
            { var me = Real(120); me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, host.World.Tick + 60) }; Go(30); double t = Engine.Seconds; AudioSource.Played.Clear(); W(); Go(140); Out($"TURN while he knows of the stun: {Text(t)}"); }
            { var me = Real(120); double t = Engine.Seconds; W(); Go(400); Out($"one TURN and 6 s: {Text(t)}"); t = Engine.Seconds; AudioSource.Played.Clear(); me.Abilities[1] = new AbilityState(1, 0, 0); Go(30); W(); Go(60); Out($"  the next TURN: {Text(t)}"); }
        }

        [Test]
        public void N2_click_in_a_long_frame()
        {
            Join(); Play(110);
            foreach (double long_ in new[] { 0.05, 0.1, 0.15, 0.3 }) { AudioSource.Played.Clear(); screen.Sounds.Click(Sound.Buy); Hang(long_); for (int i = 0; i < 20; i++) Engine.Frame(); Out($"CLICK in a frame of {long_} s: heard {AudioSource.Played.Count}"); }
        }

        [Test]
        public void N3_real_match_hangs()
        {
            Engine.Clear(); OpenGame();
            screen.Leave();
            for (int i = 0; i < 1; i++) { }
            Out("skip");
        }

        [Test]
        public void N6_real_field_hangs()
        {
            Engine.Clear();
            Engine.Scenes["Boot"] = () => { var camera = new GameObject("Main Camera"); camera.AddComponent<Camera>(); var boot = new GameObject("Boot").AddComponent<BootScene>(); boot.View = camera.AddComponent<RelayCamera>(); boot.Plain = new Material(new Shader()); };
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Boot"); Engine.Frame();
            screen = new GameObject("Another").AddComponent<DuelScreen>();
            screen.Open(UnityEngine.Object.FindAnyObjectByType<RelayCamera>(), new Material(new Shader()), LaunchOptions.Read(new[] { LaunchOptions.MapArgument, "full" }));
            for (int i = 0; i < 12_000 && !screen.IsReady; i++) { Engine.Frame(); System.Threading.Thread.Sleep(5); }
            host = new MatchHost(new MatchSettings { StartPlayers = 1, Map = Relay.Content.MatchMaps.FullCrossroads, Bots = BotSkill.Regular });
            screen.Join(() => { var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 40, jitterMs: 5), 3); host.Add(far); return near; }, 0);
            void G(int f) { for (; f > 0; f--) { Engine.Frame(); host.Advance((long)(Engine.Seconds * 1000)); } }
            G(60 * 62); // the first waves meet
            host.World.Heroes[0].Position = new Vec2(0, 26_000); host.World.Heroes[0].ImmuneEndTick = 99_999; G(300);
            foreach (double hang in new[] { 0.3, 1, 5, 9 })
            {
                AudioSource.Played.Clear(); double t = Engine.Seconds; G(60); int usual = AudioSource.Played.Count;
                for (double s = Engine.Seconds; s < Engine.Seconds + hang; s += 0.03) host.Advance((long)(s * 1000));
                AudioSource.Played.Clear(); Hang(hang); int first = AudioSource.Played.Count; string names = string.Join(" ", Names()); G(6); int soon = AudioSource.Played.Count; G(54);
                Out($"FIELD hang of {hang} s: in the second before {usual}, in the first frame after it {first} ({names}), 0.1 s later {soon}, a second later {AudioSource.Played.Count}; {screen.Session.Client.Status}, units {screen.Session.Client.State.Newest?.Match?.Units.Count}");
            }
        }

        [Test]
        public void N5_stuns()
        {
            foreach (int delay in new[] { 10, 60, 120 })
            {
                var me = Real(delay, 9); double t = Engine.Seconds;
                me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, host.World.Tick + 60) }; Go(30); me.Statuses = Array.Empty<Status>(); Go(30);
                me.Statuses = new[] { new Status(StatusKind.Stun, 5, 0, host.World.Tick + 15) }; Go(120);
                Out($"STUN of 60 ends early after 15, a short one 15 later, delay {delay}: {Text(t)}");
                me = Real(delay, 9); t = Engine.Seconds;
                me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, host.World.Tick + 15) }; Go(36);
                me.Statuses = new[] { new Status(StatusKind.Stun, 5, 0, host.World.Tick + 15) }; Go(120);
                Out($"two STUNS of 15, 3 ticks between them, delay {delay}: {Text(t)}");
            }
        }
    }
}
'''
helpers=body('rv/rev.py'); second=body('rv/rev2.py')
helpers=helpers[:helpers.rindex('    }\n}')]
second=second[second.index('        [Test]'):]; second=second[:second.rindex('    }\n}')]
new=re.sub(r'\n        \[Test\]\n        public void N3.*?\n        }\n','\n',new,flags=re.S)
s=base[:i].replace('public class SoundTests','public class ReviewSounds')+base[base.index('        private MatchHost host;'):base.index('        /// <summary>The own hero lives ahead')]+base[base.index('        // One frame that takes this long.'):base.index('        [TestCase(true)]\n        [TestCase(false)]\n        public void After_a_hang')]+helpers+second+new
open('Tests/Unity/Relay.Game.CloudTests/Sound/ReviewSounds.cs','w').write(s)
r=subprocess.run(['dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','--filter','Name~N5|Name~N6'],capture_output=True,text=True)
o=r.stdout; print('\n'.join(l for l in o.splitlines() if 'error' in l or 'Failed' in l or 'Passed!' in l or 'Exception' in l)[:3000])
print(open('/tmp/rev.txt').read() if __import__('os').path.exists('/tmp/rev.txt') else 'nothing')
