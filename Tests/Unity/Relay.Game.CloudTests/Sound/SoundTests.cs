using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.DevNet;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>Only in the cloud: what is heard of a match, when, and how loud, as the whole window hands it to Unity.</summary>
    public class SoundTests
    {
        private const int Me = 1, Braum = 2, Kite = 3, Foe = 4, FoeBraum = 5, FoeKite = 6, RedUpperGate = 15;
        private const double Frame = 1 / 60.0, Tick = 1 / 30.0;
        private DuelScreen screen;
        private FakeServer server;

        [SetUp]
        public void OpenGame()
        {
            Engine.Scenes["Boot"] = () =>
            {
                var camera = new GameObject("Main Camera");
                camera.AddComponent<Camera>();
                var boot = new GameObject("Boot").AddComponent<BootScene>();
                boot.View = camera.AddComponent<RelayCamera>();
                boot.Plain = new Material(new Shader());
            };
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Boot");
            Engine.Frame();
            screen = UnityEngine.Object.FindAnyObjectByType<DuelScreen>();
            AudioSource.Played.Clear();
        }

        [TearDown]
        public void CloseGame() => Engine.Clear();

        private void Join(bool three = false, int seat = 0)
        {
            server = new FakeServer();
            screen.Join(() => server, seat);
            Engine.Frame();
            server.GiveSeat(seat, three ? FakeServer.Three() : null);
        }

        private static HeroSnapshot[] Near() => FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 2_000, 0), FakeServer.Hero(Braum, 0, 2_000), FakeServer.Hero(Kite, 0, 4_000),
            FakeServer.Hero(FoeBraum, 2_000, 2_000), FakeServer.Hero(FoeKite, 2_000, 4_000));

        // From tick 100 on, a snapshot every second tick, as the real server.
        private void Play(int until, Action<int> on = null, Func<int, HeroSnapshot[]> heroes = null, int from = 100)
        {
            for (int tick = from; tick < until; tick += 2)
            {
                on?.Invoke(tick);
                server.Show(tick, heroes?.Invoke(tick) ?? Near());
                for (int i = 0; i < 4; i++) Engine.Frame();
            }
        }

        private static string[] Names() => AudioSource.Played.Select(p => p.Clip.Substring(0, p.Clip.LastIndexOf('_'))).ToArray();
        private static PlayedSound The(string name) => AudioSource.Played.Single(p => p.Clip.StartsWith(name + "_"));
        private static PlayedSound[] All(string name) => AudioSource.Played.Where(p => p.Clip.StartsWith(name + "_")).ToArray();

        // ---- the own hero ----------------------------------------------------------------------------------------------------------------------

        /// <summary>What he does is heard on the press, before the server has said a word. What hits waits for that word.</summary>
        [Test]
        public void On_the_press()
        {
            Join();
            Play(110);
            AudioSource.Played.Clear();
            double pressed = Engine.Seconds;
            server.Mine = FakeServer.Own(h => h.Cast = new ActiveCast(1, AbilitySlot.Q, 110, h.Facing));
            Play(130, from: 110);
            Assert.Greater(All("swing").Length, 1);
            CollectionAssert.DoesNotContain(Names(), "jab");
            // The first blow falls on tick 5 of the cast, and the sleeve sounds a moment before.
            Assert.AreEqual(4.2 * Tick - SoundTable.Sounds[(int)Sound.Swing].Mark / 1000, All("swing")[0].At - pressed, 5 * Tick);
            double told = Engine.Seconds;
            server.Happen(115, 77, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            server.Happen(115, 77, Me, Foe, SimEventKind.Damage, 55);
            Play(132, from: 130);
            Assert.LessOrEqual(The("jab").At - told, 2.5 * Frame, "in the very frame that hears of it");
        }

        /// <summary>The same with a real key, the real server and 240 ms there and back: every sleeve on its tick after the press, every blow once.</summary>
        [Test]
        public void On_the_press_against_the_real_server()
        {
            var host = new MatchHost(new MatchSettings { StartPlayers = 1 });
            screen.Join(() =>
            {
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 120), 3);
                host.Add(far);
                return near;
            }, 0);
            void Go(int frames)
            {
                for (; frames > 0; frames--)
                {
                    Engine.Frame();
                    host.Advance((long)(Engine.Seconds * 1000));
                }
            }
            Go(120);
            HeroState me = host.World.Heroes[0], foe = host.World.Heroes[3];
            foe.Position = me.Position + new Vec2(1_500, 0);
            Go(60);
            Mouse.current.position.Value = new Vector2(1_200f, 540f);
            AudioSource.Played.Clear();
            double pressed = Engine.Seconds;
            Keyboard.current.qKey.wasPressedThisFrame = true;
            Go(150);
            PlayedSound[] swings = All("swing"), jabs = All("jab");
            double mark = SoundTable.Sounds[(int)Sound.Swing].Mark / 1000;
            Assert.AreEqual(5, swings.Length, string.Join(" ", AudioSource.Played.Select(p => $"{p.Clip}@{p.At - pressed:0.00}")));
            Assert.AreEqual(4.2 * Tick - mark, swings[0].At - pressed, Tick + 2 * Frame, "long before the server can know of it");
            foreach (var (swing, tick) in swings.Zip(new[] { 0, 9, 18, 27, 43 })) Assert.AreEqual(tick * Tick, swing.At - swings[0].At, 1.6 * Frame);
            CollectionAssert.AreEqual(new[] { "jab_1", "jab_2", "jab_3", "jab_4" }, jabs.Select(p => p.Clip));
            Assert.Greater(jabs[0].At - pressed, 0.24, "nobody is hit before the server says so");
            Assert.AreEqual(1, All("q_last").Length);
            Mouse.current.position.Value = default;
        }

        private MatchHost host;
        private MatchClient other;

        // A real match over a line with this delay one way, and a second player in seat 3.
        private void JoinReal(int delay, params HeroDef[] heroes)
        {
            host = new MatchHost(new MatchSettings { StartPlayers = 2, Heroes = heroes });
            screen.Join(() =>
            {
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: delay), 3);
                host.Add(far);
                return near;
            }, 0);
            var (his, there) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 10), 4);
            host.Add(there);
            other = new MatchClient(his, 1, 3, null, "Li");
            Go(200);
            Assert.AreEqual(ClientStatus.Playing, other.Status);
        }

        private void Go(int frames)
        {
            for (; frames > 0; frames--)
            {
                Engine.Frame();
                host.Advance((long)(Engine.Seconds * 1000));
                other.Update((long)(Engine.Seconds * 1000));
            }
        }

        /// <summary>The own hero lives ahead of the snapshots, so his stun is over while the newest one still names it.</summary>
        [TestCase(10)]
        [TestCase(40)]
        [TestCase(120)]
        public void A_shoulder_stuns_me_once(int delay)
        {
            JoinReal(delay, JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero, BraumKit.Hero, JinwooKit.Hero, KiteKit.Hero);
            Assert.IsTrue(screen.Bodies.Stage.Has(Me));
            host.World.Heroes[3].Position = host.World.Heroes[0].Position + new Vec2(2_500, 0);
            Go(60);
            for (int time = 1; time <= 2; time++)
            {
                Assert.IsTrue(other.Cast(AbilitySlot.E, host.World.Heroes[0].Position));
                Go(180);
                Assert.AreEqual(time, All("stun").Length, "one for each");
                Assert.AreEqual(time, All("bash_big").Length);
                host.World.Heroes[3].Position = host.World.Heroes[0].Position + new Vec2(2_500, 0);
                Go(600); // his shoulder is ready again
            }
        }

        /// <summary>Nothing of it is played ahead, so it would come 240 ms late. It is heard on the press, and once.</summary>
        [Test]
        public void Kites_turn_is_heard_on_the_press()
        {
            JoinReal(120, KiteKit.Hero, BraumKit.Hero, JinwooKit.Hero, BraumKit.Hero, JinwooKit.Hero, KiteKit.Hero);
            AudioSource.Played.Clear();
            double pressed = Engine.Seconds;
            Keyboard.current.wKey.wasPressedThisFrame = true;
            Go(6);
            // Again, in a hurry, before the answer to the first can be here.
            Assert.IsTrue(screen.Session.Own.Buttons[(int)AbilitySlot.W].IsReady);
            Keyboard.current.wKey.wasPressedThisFrame = true;
            Go(54);
            Assert.AreEqual(0.02, The("turn").At - pressed, 1.5 * Frame);
            // It is not ready, so nothing is heard and nothing is done.
            Keyboard.current.wKey.wasPressedThisFrame = true;
            Go(60);
            Assert.AreEqual(1, All("turn").Length);
        }

        // One frame that takes this long.
        private static void Hang(double seconds)
        {
            var frame = typeof(Engine).GetProperty(nameof(Engine.FrameSeconds));
            double usual = Engine.FrameSeconds;
            frame.SetValue(null, seconds);
            Engine.Frame();
            frame.SetValue(null, usual);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void After_a_hang_the_past_is_not_heard(bool hasBodies)
        {
            if (!hasBodies) screen.ShowBodiesOf(_ => false);
            Join();
            Play(110);
            AudioSource.Played.Clear();
            for (int i = 0; i < 100; i++)
            {
                int tick = 112 + 3 * i;
                server.Happen(tick, 50 + i, i % 2 == 0 ? Me : Foe, i % 2 == 0 ? Foe : Me, i % 5 == 0 ? SimEventKind.Blocked : SimEventKind.Damage, 50);
                if (i % 10 == 0) server.Announce(tick, MatchEventKind.GoldEarned, Me, 101, 20);
                if (i % 10 == 0) server.Smithed(tick, SmithEventKind.Kneeled);
            }
            server.Show(412, Near());
            Hang(10);
            for (int i = 0; i < 60; i++) Engine.Frame();
            Assert.LessOrEqual(AudioSource.Played.Count, 6, string.Join(" ", Names()));
            CollectionAssert.DoesNotContain(Names(), "smith_kneel");
            CollectionAssert.DoesNotContain(Names(), "gold");

            // A Q is running when the window hangs for two seconds. Its sleeves are over.
            AudioSource.Played.Clear();
            server.Happen(414, 300, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            Play(418, from: 414);
            Hang(2);
            for (int i = 0; i < 60; i++) Engine.Frame();
            Assert.LessOrEqual(All("swing").Length, 1);
        }

        /// <summary>However long the frame was in which he began: the heel is heard on its tick, and not earlier by that frame.</summary>
        [Test]
        public void A_long_frame_moves_no_sound()
        {
            Join();
            Play(112);
            AudioSource.Played.Clear();
            server.Happen(112, 9, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
            server.Show(112, Near());
            Hang(0.3);
            Act kick = screen.Bodies.Stage.Actor(Foe).Newest;
            double heel = Engine.Seconds + (kick.Start + 12 - screen.Bodies.Stage.Actor(Foe).Time) * Tick;
            Assert.Greater(heel, Engine.Seconds + 0.05);
            for (int i = 0; i < 40; i++) Engine.Frame();
            Assert.AreEqual(heel, The("r_kick").At, 1.1 * Frame);
        }

        /// <summary>A click and a press belong to the frame in which they are made, not to the one before it.</summary>
        [Test]
        public void A_click_is_not_lost_in_a_long_frame()
        {
            JoinReal(120, KiteKit.Hero, BraumKit.Hero, JinwooKit.Hero, BraumKit.Hero, JinwooKit.Hero, KiteKit.Hero);
            AudioSource.Played.Clear();
            screen.Sounds.Click(Sound.Buy);
            Keyboard.current.wKey.wasPressedThisFrame = true;
            Hang(0.4);
            Go(2);
            CollectionAssert.AreEquivalent(new[] { "buy", "turn" }, Names());
        }

        /// <summary>Another match counts its ticks from the start, and its stuns are new ones.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void The_stuns_of_the_match_before_are_forgotten(bool isMine)
        {
            for (int match = 0; match < 2; match++)
            {
                AudioSource.Played.Clear();
                Join();
                int at = match == 0 ? 160 : 110;
                Play(at + 30, tick => { if (tick == at) server.Happen(at, 9, isMine ? Foe : Me, isMine ? Me : Foe, SimEventKind.StatusApplied, (int)StatusKind.Stun); });
                Assert.AreEqual(1, All("stun").Length, $"match {match}");
            }
        }

        [Test]
        public void A_sound_that_waited_too_long_is_dropped()
        {
            var player = new SoundPlayer(new GameObject("Test").transform);
            player.Update(1, Frame);
            player.Play(Sound.RKick, 0.4);
            player.Play(Sound.Stun, 1.95);
            player.Update(3, 2);
            CollectionAssert.AreEqual(new[] { "stun" }, Names(), "0.05 s is no harm");
            // What is still to come is not heard before its time, however long the frame was. And the time counts from the frame in which it is asked for.
            AudioSource.Played.Clear();
            player.Tell(5);
            player.Play(Sound.RKick, 0.4);
            player.Play(Sound.Dash, -0.2);
            player.Update(5, 2);
            CollectionAssert.IsEmpty(Names());
            player.Update(5.39, Frame);
            CollectionAssert.IsEmpty(Names());
            player.Update(5.4, Frame);
            CollectionAssert.AreEqual(new[] { "r_kick" }, Names());
        }

        [Test]
        public void The_blows_of_Q_climb_and_the_last_one_is_another()
        {
            Join();
            int[] blows = { 109, 118, 127, 136, 152 };
            Play(174, tick =>
            {
                if (tick == 104) server.Happen(104, 7, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
                foreach (int blow in blows.Where(b => b == tick || b == tick - 1)) server.Happen(blow, 7, Foe, Me, SimEventKind.Damage, 55);
            });
            Assert.AreEqual("jab_1 jab_2 jab_3 jab_4", string.Join(" ", All("jab").Select(p => p.Clip)), string.Join(" ", AudioSource.Played.Select(p => $"{p.Clip}@{p.At:0.00}")));
            Assert.Greater(The("q_last").At, All("jab").Last().At);
            Assert.AreEqual(5, All("swing").Length);
        }

        /// <summary>Between the press and the heel lie twelve ticks, whatever the picture does.</summary>
        [Test]
        public void The_kick_sounds_with_the_heel_and_the_dragon_stops_when_it_is_gone()
        {
            Join();
            PlayedSound? dragon = null;
            float after = -1f;
            Play(160, tick =>
            {
                if (tick == 104) server.Happen(104, 9, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
                if (tick == 116) server.Happen(116, 9, Foe, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
                if (tick == 122) server.Happen(122, 9, Foe, Me, SimEventKind.Executed, 40, isLethal: true);
                if (tick == 122) dragon = The("r_dragon");
                if (tick == 130) after = dragon.Value.Source.clip.name.EndsWith(dragon.Value.Clip) && dragon.Value.Source.isPlaying ? dragon.Value.Source.volume : 0f;
            });
            CollectionAssert.IsSubsetOf(new[] { "r_leap", "r_flip", "r_kick", "r_dragon", "r_hit", "r_kill" }, Names());
            Assert.AreEqual(9.5 * Tick, The("r_kick").At - The("r_leap").At, 1.6 * Frame);
            Assert.AreEqual(0f, after);
        }

        /// <summary>Closed eyes: a miss is a sleeve and then nothing. A first block rings, the next ones do not.</summary>
        [Test]
        public void A_miss_a_hit_and_a_block_are_three_sounds()
        {
            Join();
            void Punch(int tick, int at, SimEventKind end, int cast, int by = Foe)
            {
                if (tick == at) server.Happen(at, cast, by, by == Foe ? Me : Foe, SimEventKind.AttackStarted);
                if (tick == at + 6) server.Happen(at + 6, cast, by, by == Foe ? Me : Foe, end, end == SimEventKind.Miss ? 0 : 100);
            }
            Play(120, t => Punch(t, 104, SimEventKind.Miss, 5));
            CollectionAssert.AreEqual(new[] { "swing" }, Names());
            AudioSource.Played.Clear();
            Play(140, t => Punch(t, 124, SimEventKind.Damage, 6), from: 120);
            CollectionAssert.AreEqual(new[] { "swing", "basic_hit" }, Names());
            AudioSource.Played.Clear();
            Play(200, t =>
            {
                if (t == 142) server.Happen(142, 8, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
                Punch(t, 150, SimEventKind.Blocked, 9, Me);
                Punch(t, 170, SimEventKind.Blocked, 10, Me);
            }, from: 140);
            CollectionAssert.AreEqual(new[] { "perfect", "guard_hit" }, Names().Where(n => n == "perfect" || n == "guard_hit" || n == "basic_hit"));
        }

        [Test]
        public void A_move_that_is_stopped_is_not_heard_to_its_end()
        {
            Join();
            Play(150, tick =>
            {
                if (tick == 104) server.Happen(104, 9, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
                if (tick == 108) server.Happen(108, 9, Foe, 0, SimEventKind.CastCancelled, (int)AbilitySlot.R);
                if (tick == 108) server.Happen(108, 10, Me, Foe, SimEventKind.StatusApplied, (int)StatusKind.Stun);
            });
            CollectionAssert.DoesNotContain(Names(), "r_kick");
            CollectionAssert.DoesNotContain(Names(), "r_dragon");
            Assert.AreEqual(1, All("stun").Length);
            Assert.IsFalse(The("r_leap").Source.isPlaying);
        }

        // ---- the others ----------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void Kite_and_Braum_sound_without_a_body()
        {
            Join(three: true);
            Play(180, tick =>
            {
                if (tick == 104) server.Happen(104, 5, FoeKite, Me, SimEventKind.AttackStarted);
                if (tick == 116) server.Happen(116, 5, FoeKite, Me, SimEventKind.Damage, 76);
                if (tick == 120) server.Happen(120, 6, FoeKite, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
                if (tick == 126) server.Happen(126, 6, FoeKite, 0, SimEventKind.CastReleased, (int)AbilitySlot.Q);
                if (tick == 130) server.Happen(130, 6, FoeKite, Me, SimEventKind.Damage, 145);
                if (tick == 134) server.Happen(134, 7, FoeBraum, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
                if (tick == 140) server.Happen(140, 7, FoeBraum, Me, SimEventKind.Damage, 155);
                if (tick == 150) server.Happen(150, 8, FoeBraum, Me, SimEventKind.AttackStarted);
                if (tick == 160) server.Happen(159, 8, FoeBraum, Me, SimEventKind.Damage, 92);
            });
            CollectionAssert.AreEqual(new[] { "arrow_shot", "arrow_hit", "thread_shot", "thread_hit", "heavy_swing", "bash_big", "heavy_swing", "bash_hit" }, Names());
        }

        [Test]
        public void A_bow_that_is_lowered_does_not_sound()
        {
            Join(three: true);
            Play(140, tick =>
            {
                if (tick == 104) server.Happen(104, 6, FoeKite, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
                if (tick == 112) server.Happen(112, 6, FoeKite, 0, SimEventKind.CastCancelled, (int)AbilitySlot.R);
            });
            CollectionAssert.AreEqual(new[] { "rail_aim" }, Names());
            Assert.IsFalse(The("rail_aim").Source.isPlaying);
        }

        [Test]
        public void Whoever_falls_is_heard_once()
        {
            foreach (bool three in new[] { false, true })
            {
                AudioSource.Played.Clear();
                Join(three);
                double fell = 0;
                for (int tick = 100; tick < 150; tick += 2)
                {
                    server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(FoeBraum, 2_000, 0, hp: tick < 110 ? 500 : 0)));
                    for (int i = 0; i < 4; i++)
                    {
                        Engine.Frame();
                        if (fell == 0 && screen.Poses.Any(p => p.EntityId == FoeBraum && !p.IsAlive)) fell = Engine.Seconds;
                    }
                }
                Assert.AreEqual(1, All("death").Length, three ? "a stand-in" : "a body");
                // His knees touch the ground on tick 14, half a second into the file. So the file starts when he falls.
                Assert.AreEqual(fell, The("death").At, 1.5 * Frame);
            }
        }

        // ---- how loud ---------------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void My_blows_are_louder_than_those_of_others_and_near_ones_louder_than_far_ones()
        {
            float mine = Heard(Me, Foe, 2_000).Volume, blowOnMe = Heard(Foe, Me, 2_000).Volume, others = Heard(Foe, FoeBraum, 2_000).Volume, far = Heard(Foe, FoeBraum, 14_000).Volume;
            Assert.AreEqual(mine, blowOnMe, 0.001f);
            Assert.AreEqual(SoundTable.OtherHero, 20 * Math.Log10(others / mine), 0.1);
            Assert.AreEqual(-6, 20 * Math.Log10(far / others), 0.8, "14.5 m");
            Assert.AreEqual(0f, Heard(Foe, FoeBraum, 27_000).Volume);
            Assert.Less(Heard(Foe, FoeBraum, 14_000).Hertz, 9_000f, "duller too");
            Assert.Greater(Heard(Foe, FoeBraum, 10_000).Side, 0.1f, "to the right");
            Assert.Less(Heard(Foe, FoeBraum, -10_000).Side, -0.1f, "to the left");
        }

        // One blow of somebody at x, and how it was started.
        private (float Volume, float Hertz, float Side) Heard(int by, int at, int x)
        {
            AudioSource.Played.Clear();
            Join();
            HeroSnapshot[] Stand(int _) => FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(FoeBraum, x + 500, 0), FakeServer.Hero(Foe, x, 0));
            Play(110, heroes: Stand);
            server.Happen(110, 5, by, at, SimEventKind.Damage, 50);
            server.Show(110, Stand(0));
            Engine.Frame();
            if (All("basic_hit").Length == 0) return default;
            PlayedSound hit = The("basic_hit");
            return (hit.Source.volume, hit.Hertz, hit.Side);
        }

        [Test]
        public void The_sliders_of_the_settings_count_at_once()
        {
            Join();
            Play(110);
            screen.Settings.Set(SettingId.Master, 50);
            screen.Settings.Set(SettingId.Effects, 50);
            screen.Settings.Set(SettingId.Interface, 100);
            screen.Sounds.Click(Sound.Buy);
            server.Happen(110, 5, Me, Foe, SimEventKind.Damage, 50);
            server.Show(110, Near());
            Engine.Frame();
            Assert.AreEqual(0.25 * Math.Pow(10, SoundTable.Sounds[(int)Sound.BasicHit].Volume / 20), The("basic_hit").Source.volume, 0.001);
            Assert.AreEqual(0.5 * Math.Pow(10, SoundTable.Sounds[(int)Sound.Buy].Volume / 20), The("buy").Source.volume, 0.001);
            screen.Settings.Set(SettingId.Master, 0);
            Engine.Frame();
            Assert.AreEqual(0f, The("basic_hit").Source.volume);
        }

        [Test]
        public void A_great_blow_pushes_the_rest_down_and_lets_go()
        {
            Join();
            Play(110);
            server.Happen(110, 5, Me, Foe, SimEventKind.Damage, 50);
            server.Show(110, Near());
            Engine.Frame();
            float before = The("basic_hit").Source.volume;
            server.Happen(110, 6, Foe, Me, SimEventKind.Blocked, 50);
            Engine.Frame();
            Engine.Frame();
            Engine.Frame();
            Assert.AreEqual(1, All("perfect").Length);
            Assert.AreEqual(SoundTable.DuckBy, 20 * Math.Log10(The("basic_hit").Source.volume / before), 0.1);
            Assert.AreEqual(1f, SoundMix.Duck(SoundTable.DuckDown + SoundTable.DuckHold + SoundTable.DuckBack + 0.01));
        }

        // ---- the field -----------------------------------------------------------------------------------------------------------------------------------

        private void PlayMatch(int until, Action<int> on, int from = 100) => Play(until, tick =>
        {
            if (tick == 100) server.Match = FakeServer.Units();
            on(tick);
        }, from: from);

        [Test]
        public void One_blow_on_many_minions_is_one_sound()
        {
            Join();
            UnitSnapshot[] minions = Enumerable.Range(0, 5).Select(i => FakeServer.Minion(101 + i, Team.Red, 1_500, 300 * i)).ToArray();
            PlayMatch(130, tick =>
            {
                server.Match = FakeServer.Units(others: minions);
                if (tick != 110) return;
                for (int i = 0; i < 5; i++) server.Happen(110, 5, Me, 101 + i, SimEventKind.Damage, 50);
                server.Announce(110, MatchEventKind.GoldEarned, Me, 101, 20);
                server.Announce(110, MatchEventKind.GoldEarned, Me, 102, 20);
            });
            CollectionAssert.AreEqual(new[] { "minion_hit", "gold" }, Names());
            Assert.AreEqual(2.4 * Tick, The("gold").At - The("minion_hit").At, 1.1 * Frame);
        }

        [Test]
        public void A_gate_is_wood_and_its_fall_is_heard_once()
        {
            Join();
            var place = FakeServer.Units().Units.Single(u => u.Id == RedUpperGate);
            PlayMatch(160, tick =>
            {
                if (tick == 110) server.Happen(110, 5, Me, RedUpperGate, SimEventKind.Damage, 50);
                if (tick >= 120) server.Match = FakeServer.Units(others: new UnitSnapshot(RedUpperGate, UnitKind.Gate, Team.Red, place.Position, place.Facing, 0));
            });
            Assert.AreEqual(1, All("gate_fall").Length);

            // Whoever comes later does not hear it again.
            AudioSource.Played.Clear();
            Join();
            Play(130, tick => server.Match = FakeServer.Units(others: new UnitSnapshot(RedUpperGate, UnitKind.Gate, Team.Red, place.Position, place.Facing, 0)));
            Assert.AreEqual(1, screen.Match.Panel.Fallen.Count);
            CollectionAssert.DoesNotContain(Names(), "gate_fall");
        }

        [Test]
        public void Minions_clash_and_never_take_all_the_voices()
        {
            Join();
            PlayMatch(180, tick => server.Match = FakeServer.Units(others: Enumerable.Range(0, 40).Select(i => FakeServer.Minion(101 + i, i % 2 == 0 ? Team.Red : Team.Blue, 500 * (i % 10) - 4_000, 700 * (i / 10) - 1_000,
                attack: new UnitAttack(101 + (i + 1) % 40, tick <= 110 ? 110 : 110 + 14 * ((tick - 110 + 13) / 14)))).ToArray()));
            Assert.Greater(All("minion_clash").Length, 3);
            foreach (var moment in All("minion_clash").GroupBy(p => p.At)) Assert.LessOrEqual(moment.Count(), 40);
            Assert.LessOrEqual(All("minion_clash").Select(p => p.Source).Distinct().Count(), SoundTable.AtOnce / 2, "the rest of the voices is free for heroes");
        }

        [Test]
        public void The_Smith_is_heard()
        {
            Join();
            Vec2 at = SmithState.Place, way = new Vec2(1_000, 0);
            PlayMatch(200, tick =>
            {
                switch (tick)
                {
                    case 104: server.Smithed(tick, SmithEventKind.Warned); break;
                    case 110: server.Smithed(tick, SmithEventKind.WindupStarted, way: way); break;
                    case 120: server.Smithed(tick, SmithEventKind.WaveLeft, place: at, way: way); break;
                    case 130: server.Smithed(tick, SmithEventKind.SealBroken, Me, place: at, way: way); break;
                    case 140: server.Smithed(tick, SmithEventKind.Kneeled); break;
                    case 150: server.Smithed(tick, SmithEventKind.ClaimStarted, Me, Team.Blue); break;
                    case 160: server.Smithed(tick, SmithEventKind.Claimed, Me, Team.Blue, lane: SmithLane.Upper); break;
                }
            });
            string[] all = { "smith_warn", "smith_windup", "smith_strike", "seal_break", "smith_kneel", "claim_start", "claimed" };
            // He stands in the middle, and so does this player's camera.
            CollectionAssert.AreEqual(all, Names());
        }

        /// <summary>The shop says itself what is to be heard, and only when the server has answered.</summary>
        [Test]
        public void The_shop_is_heard()
        {
            var view = new GameObject("Shop Camera").AddComponent<Camera>();
            var heard = new List<Sound>();
            var shop = new MadeUpShop { Earned = 5_000 };
            var window = new ShopWindow { Heard = heard.Add };
            float now = 0f;
            void Do(ShopButtons pressed) => window.Update(shop, pressed, view, now += 2f);
            Sound[] New()
            {
                Sound[] all = heard.ToArray();
                heard.Clear();
                return all;
            }
            Do(default);
            CollectionAssert.IsEmpty(New(), "what he already has is not heard");
            Do(new ShopButtons { Toggle = true });
            CollectionAssert.AreEqual(new[] { Sound.WindowOpen }, New());
            Do(new ShopButtons { BuyNext = true });
            CollectionAssert.IsEmpty(New(), "asked for is not bought");
            Do(default);
            CollectionAssert.AreEqual(new[] { Sound.Buy }, New());
            Do(new ShopButtons { Undo = true });
            Do(default);
            CollectionAssert.AreEqual(new[] { Sound.Sell }, New());
            Do(new ShopButtons { Undo = true });
            CollectionAssert.AreEqual(new[] { Sound.Refused }, New());
            Do(new ShopButtons { Toggle = true });
            CollectionAssert.AreEqual(new[] { Sound.WindowClose }, New());
        }

        [TestCase(MatchOutcome.BlueWins, "victory")]
        [TestCase(MatchOutcome.RedWins, "defeat")]
        [TestCase(MatchOutcome.Draw, null)]
        public void The_end_is_heard_once(MatchOutcome outcome, string sound)
        {
            Join();
            Play(110);
            server.Finish(outcome, 110);
            for (int i = 0; i < 60; i++) Engine.Frame();
            CollectionAssert.AreEqual(sound == null ? new string[0] : new[] { sound }, Names());
        }

        // ---- the voices ----------------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void The_same_take_never_comes_twice_in_a_row()
        {
            Join();
            Play(110);
            int cast = 20;
            Play(330, tick => { if (tick % 10 == 0) server.Happen(tick, cast++, Me, Foe, SimEventKind.Damage, 50); }, from: 110);
            string[] takes = All("basic_hit").Select(p => p.Clip).ToArray();
            Assert.AreEqual(22, takes.Length);
            for (int i = 1; i < takes.Length; i++) Assert.AreNotEqual(takes[i - 1], takes[i]);
            Assert.AreEqual(5, takes.Distinct().Count(), "all of them come");
            Assert.Greater(All("basic_hit").Select(p => p.Pitch).Distinct().Count(), 20);
        }

        [Test]
        public void When_all_voices_sound_the_least_important_gives_way()
        {
            var player = new SoundPlayer(new GameObject("Test").transform);
            player.Update(1, Frame);
            // The oldest of all matters more than the others, so it is not the one to go.
            player.Play(Sound.Dash);
            player.Update(1.0005, Frame);
            foreach (Sound small in new[] { Sound.MinionClash, Sound.MinionShot, Sound.MinionHit, Sound.Swing })
                for (int i = 0; i < 3; i++) player.Play(small);
            player.Update(1.001, Frame);
            Assert.AreEqual(SoundTable.AtOnce, player.Count);
            player.Play(Sound.RKick);
            player.Update(1.002, Frame);
            Assert.AreEqual(1, All("r_kick").Length);
            Assert.AreEqual(SoundTable.AtOnce, player.Count);
            Assert.AreNotSame(The("dash").Source, The("r_kick").Source);

            // And the other way round a small one is not heard at all.
            player.Silence();
            AudioSource.Played.Clear();
            foreach (Sound great in new[] { Sound.RKick, Sound.RHit, Sound.QLast, Sound.Perfect })
                for (int i = 0; i < 3; i++) player.Play(great);
            player.Update(1.003, Frame);
            Assert.AreEqual(SoundTable.AtOnce, player.Count);
            player.Play(Sound.MinionClash);
            player.Update(1.004, Frame);
            CollectionAssert.DoesNotContain(Names(), "minion_clash");
            Assert.AreEqual(12, AudioSource.Played.Count(p => !p.Clip.StartsWith("minion")));
            Assert.AreEqual(12, player.Count);
        }

        // ---- nothing that is not mine to know -------------------------------------------------------------------------------------------------------------

        /// <summary>The server names nobody who is out of sight. If a word comes for one who has just left, he is not heard either.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void A_blow_on_somebody_unseen_is_not_heard(bool three)
        {
            Join(three);
            HeroSnapshot[] seen = Near().Where(h => h.EntityId != FoeKite).ToArray();
            Play(130, tick =>
            {
                if (tick != 112) return;
                server.Happen(tick, 20, Me, FoeKite, SimEventKind.Damage, 50);
                server.Happen(tick, 21, Kite, FoeKite, SimEventKind.Damage, 50);
                server.Happen(tick, 22, Me, FoeKite, SimEventKind.Blocked, 50);
                server.Happen(tick, 23, Me, FoeKite, SimEventKind.StatusApplied, (int)StatusKind.Stun);
            }, _ => seen);
            CollectionAssert.IsEmpty(Names());
        }

        [Test]
        public void Only_my_own_gold_and_takedowns_and_only_a_stun_is_a_stun()
        {
            Join(three: true);
            PlayMatch(150, tick =>
            {
                if (tick == 110) server.Announce(tick, MatchEventKind.GoldEarned, Kite, 101, 20);
                if (tick == 112) server.Announce(tick, MatchEventKind.HeroFell, Foe, Kite, 400);
                if (tick == 114) server.Announce(tick, MatchEventKind.HeroFell, Me, Foe, 400);
                if (tick == 116) server.Happen(tick, 30, FoeBraum, Me, SimEventKind.StatusApplied, (int)StatusKind.Slow);
                if (tick == 118) server.Happen(tick, 31, Braum, FoeBraum, SimEventKind.StatusApplied, (int)StatusKind.Slow);
            });
            CollectionAssert.IsEmpty(Names());
            PlayMatch(170, tick =>
            {
                if (tick == 152) server.Announce(tick, MatchEventKind.HeroFell, Foe, Me, 400);
                if (tick == 154) server.Happen(tick, 32, Braum, FoeBraum, SimEventKind.StatusApplied, (int)StatusKind.Stun);
            }, from: 150);
            CollectionAssert.AreEqual(new[] { "takedown", "stun" }, Names());
        }

        /// <summary>A file that is not there costs its own sound and nothing else, and it is in the log. Here every one is.</summary>
        [Test]
        public void Every_sound_of_the_table_is_in_the_build()
        {
            var errors = new List<string>();
            Application.LogCallback note = (text, _, type) => { if (type != LogType.Log) errors.Add(text); };
            Application.logMessageReceived += note;
            try
            {
                new SoundPlayer(new GameObject("Test").transform);
            }
            finally
            {
                Application.logMessageReceived -= note;
            }
            CollectionAssert.IsEmpty(errors);
            Assert.AreEqual(Enum.GetValues(typeof(Sound)).Length, SoundTable.Sounds.Length);
            Assert.AreEqual(Enum.GetValues(typeof(SoundMove)).Length, SoundTable.Moves.Length);
        }

        [Test]
        public void Another_match_begins_in_silence()
        {
            Join();
            Play(112, tick => { if (tick == 104) server.Happen(104, 9, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.R); });
            Assert.IsTrue(The("r_leap").Source.isPlaying);
            Join();
            Engine.Frame();
            Assert.IsFalse(The("r_leap").Source.isPlaying);
            AudioSource.Played.Clear();
            Play(130);
            CollectionAssert.IsEmpty(Names());
        }

        /// <summary>New memory in every frame would make the game stutter.</summary>
        [Test]
        public void Six_who_fight_make_nothing_new()
        {
            Join();
            var player = new SoundPlayer(new GameObject("Test").transform);
            var book = new SoundBook(player);
            Play(120, tick =>
            {
                if (tick == 104) for (int id = 1; id <= 6; id++) server.Happen(104, 10 + id, id, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            });
            List<HeroPose> poses = screen.Poses.ToList();
            CombatEventMessage[] blows = Enumerable.Range(1, 6).Select(i => new CombatEventMessage(120, i, 10 + i, i, i % 6 + 1, SimEventKind.Damage, 50, SimEventFlags.None)).ToArray();
            double seconds = 0;
            void Draw()
            {
                seconds += Frame;
                foreach (CombatEventMessage blow in blows) book.Hear(blow);
                book.Follow(screen.Session, null, poses, screen.Match, seconds, Frame);
            }
            for (int i = 0; i < 400; i++) Draw();
            int heard = AudioSource.Played.Count;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) Draw();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, bytes);
            Assert.Greater(AudioSource.Played.Count, heard + 50, "and they were heard");
        }

        /// <summary>Whatever goes wrong with a sound, the match goes on.</summary>
        [Test]
        public void A_fault_in_a_sound_ends_no_match()
        {
            Join();
            Play(110);
            screen.Settings = null;
            server.Happen(110, 5, Me, Foe, SimEventKind.Damage, 50);
            Play(120, from: 110);
            Assert.IsNull(screen.Sounds);
            Assert.AreEqual(6, screen.Poses.Count);
            Play(130, tick => { if (tick == 122) server.Happen(122, 6, Me, Foe, SimEventKind.Damage, 50); }, from: 120);
        }
    }
}
