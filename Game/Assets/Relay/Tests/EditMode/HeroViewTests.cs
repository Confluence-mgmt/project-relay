using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game.Tests
{
    /// <summary>Jinwoo's own body: what he is seen doing and which fire there is, from what the match says. Nothing is drawn here.</summary>
    public class HeroViewTests
    {
        private const int Me = 1, Friend = 2, Foe = 4;

        private static readonly HeroBody Body = new HeroBody(Resources.Load<TextAsset>(HeroView.Folder + "body").bytes);
        private static readonly JinwooMoves Moves = new JinwooMoves(new HeroMoves(Resources.Load<TextAsset>(HeroView.Folder + "moves").bytes, Body), Body);

        /// <summary>A little match: heroes stand where a test puts them, and events come on their tick. Everybody is drawn on the server's tick.</summary>
        private sealed class Match
        {
            public readonly CastBook Book = new CastBook(_ => true);
            public readonly HeroStage Stage;
            public readonly HeroFire Fire;
            public readonly Dictionary<int, (float X, float Y, int Hp, WindupSnapshot? Windup)> Heroes = new Dictionary<int, (float, float, int, WindupSnapshot?)>();
            private readonly List<HeroPose> poses = new List<HeroPose>();
            private readonly List<CombatEventMessage> waiting = new List<CombatEventMessage>();
            public Func<int, OwnSnapshot> Own;
            public bool LooksNorth; // the first hero, who else looks east
            public readonly List<HeroCue> Heard = new List<HeroCue>();
            public double Now, Behind; // how far in the past the others are drawn

            public Match(double now, JinwooMoves moves = null)
            {
                Stage = new HeroStage(Body, moves ?? Moves, seat => seat != 2);
                Now = now;
                Fire = new HeroFire(Stage, Body.Names.Length);
                Heroes[Me] = (0f, 0f, 1_000, null);
                Heroes[Foe] = (2f, 0f, 1_000, null);
            }

            public void Tell(int tick, int castId, int source, int target, SimEventKind kind, int amount = 0) =>
                waiting.Add(new CombatEventMessage(tick, waiting.Count + 1, castId, source, target, kind, amount, SimEventFlags.None));

            /// <summary>Plays on to this tick, four pictures a tick.</summary>
            public void Until(double tick)
            {
                while (Now < tick - 1e-9)
                {
                    Now += 0.25;
                    Frame();
                }
            }

            public void Frame()
            {
                int seen = (int)Math.Floor(Now) / 2 * 2;
                HeroSnapshot[] heroes = Heroes.OrderBy(h => h.Key).Select(h => FakeServer.Hero(h.Key, (int)(h.Value.X * 1000), (int)(h.Value.Y * 1000), h.Value.Hp, faceX: h.Key == Foe ? -1 : LooksNorth ? 0 : 1, faceY: h.Key == Me && LooksNorth ? 1 : 0, windup: h.Value.Windup)).ToArray();
                var newest = new SnapshotMessage(seen, 0, heroes, Own?.Invoke(seen) ?? FakeServer.Own());
                foreach (CombatEventMessage e in waiting.Where(e => e.Tick <= Now).ToArray())
                {
                    Book.Hear(e, newest);
                    Stage.Hear(e);
                    waiting.Remove(e);
                }
                Book.Update(newest, Now);
                Interpolation.At(new[] { newest }, seen, poses);
                Stage.Follow(poses, Array.Empty<UnitPose>(), Book, Now, Now - Behind);
                if (Own != null) Stage.ReadOwn(newest, Me);
                Heard.AddRange(Stage.Cues);
                Fire.Read(Book);
            }

            public HeroActor On(int id) => Stage.Actor(id);
        }

        private static float Apart(HeroActor actor, HeroClip clip, double tick)
        {
            BodyPose his = new BodyPose(Body.Names.Length), wanted = new BodyPose(Body.Names.Length);
            BonePlaces a = new BonePlaces(Body.Names.Length), b = new BonePlaces(Body.Names.Length);
            actor.Read(actor.Time, his);
            clip.Read(tick, wanted);
            a.Read(Body, his);
            b.Read(Body, wanted);
            return Enumerable.Range(0, Body.Names.Length).Max(i => (a.Places[i] - b.Places[i]).magnitude);
        }

        private static bool Shows(EffectSheet sheet, JinwooEffects.Sheet picture)
        {
            Rect4[] cells = JinwooEffects.Cells[(int)picture];
            for (int i = 0; i < sheet.Count * 4; i += 4)
                if (cells.Any(c => Mathf.Abs(c.Left - sheet.Picture(i).x) < 1e-6f && Mathf.Abs(c.Bottom - sheet.Picture(i).y) < 1e-6f)) return true;
            return false;
        }

        // ---- the files -------------------------------------------------------------------------------------------------------------

        [Test]
        public void His_body_stands_upright_and_looks_ahead()
        {
            Assert.AreEqual(43, Body.Names.Length);
            Vector3 toes = Body.Joints[Body.Bone("ball_r")], heel = Body.Joints[Body.Bone("foot_r")], head = Body.Joints[Body.Bone("Head")];
            Assert.Greater(toes.z, heel.z + 0.05f, "He must look along +Z, as Quaternion.LookRotation turns him.");
            Assert.Greater(toes.x, 0f, "His right side is at +X.");
            Assert.Greater(head.y, 1.4f);
            var rest = new BodyPose(Body.Names.Length);
            for (int i = 0; i < rest.Turns.Length; i++) rest.Turns[i] = new Quaternion(0f, 0f, 0f, 1f);
            rest.Hips = Body.Joints[Body.Pelvis];
            var places = new BonePlaces(Body.Names.Length);
            places.Read(Body, rest);
            Vector3[] skin = Enumerable.Range(0, Body.CornerCount).Select(i => Body.Corner(i, places)).ToArray();
            Assert.AreEqual(0f, skin.Min(p => p.y), 0.02f);
            Assert.AreEqual(1.94f, skin.Max(p => p.y), 0.04f, "as tall as he was made");

            // Unity shows the side from which the corners go clockwise. If it were the inside, all the volumes would add up to less than nothing.
            foreach (int part in new[] { 0, 1 })
            {
                int[] corners = Body.Part(part);
                double volume = 0;
                for (int i = 0; i < corners.Length; i += 3) volume += Vector3.Dot(skin[corners[i]] - new Vector3(0f, 1f, 0f), Vector3.Cross(skin[corners[i + 1]] - new Vector3(0f, 1f, 0f), skin[corners[i + 2]] - new Vector3(0f, 1f, 0f)));
                Assert.Greater(volume, 0.01, "He is inside out.");
            }
            Mesh mesh = Body.ToMesh();
            Assert.AreEqual(5, mesh.subMeshCount);
            Assert.AreEqual(Body.CornerCount, mesh.vertexCount);
            for (int i = 0; i < Body.Joints.Length; i++) Assert.Less(mesh.bindposes[i].MultiplyPoint3x4(Body.Joints[i]).magnitude, 1e-5f, $"{Body.Names[i]} does not turn around its joint");
        }

        [Test]
        public void His_moves_last_as_long_as_the_rules_say()
        {
            HeroDef kit = JinwooKit.Hero;
            Assert.AreEqual(kit.Q.ControlTick, Moves.Of(Move.Q).Ticks);
            Assert.AreEqual(kit.R.ControlTick, Moves.Of(Move.R).Ticks);
            Assert.AreEqual(kit.Basic.WindupTicks, Moves.Of(Move.BasicLeft).Hits.Single().Tick);
            int[] blows = Enumerable.Range(0, kit.Q.ControlTick).Where(t => kit.Q.Strikes.Value.LandsOn(t) || kit.Q.Finisher.Value.LandsOn(t)).ToArray();
            CollectionAssert.AreEqual(blows, Moves.Of(Move.Q).Hits.Select(h => (int)h.Tick));
            Assert.IsTrue(Moves.Of(Move.Q).IsLast(4) && !Moves.Of(Move.Q).IsLast(3));
            Assert.AreEqual(kit.SpeedMmPerSec / 1000f / Simulation.TicksPerSecond, Moves.Run.MetresPerTick, 0.002f);
            foreach (HeroClip way in Moves.Of(Move.Q).Ways) Assert.AreEqual(kit.Q.ControlTick, way.Ticks);
        }

        /// <summary>The lunge: one number mixes three punches, and only his fist gets further.</summary>
        [Test]
        public void His_fist_reaches_as_far_as_the_target_is()
        {
            const float near = JinwooEffects.LungeNear, far = JinwooEffects.LungeFar;
            float last = 0f, first = 0f;
            Vector3? foot = null;
            foreach (float metres in new[] { near - 0.8f, near, near + 0.3f * (far - near), near + 0.7f * (far - near), far, far + 3f })
            {
                var match = new Match(100);
                match.Heroes[Foe] = (metres, 0f, 1_000, null);
                match.Tell(102, 7, Me, Foe, SimEventKind.AttackStarted);
                match.Until(108);
                HeroActor me = match.On(Me);
                Assert.AreEqual(Move.BasicRight, me.Newest.Move);
                Assert.AreEqual(Math.Min(far, Math.Max(near, metres)), me.Newest.Metres, 0.02f);
                BonePlaces bones = me.Bones(me.Time, new BodyPose(Body.Names.Length));
                float reach = bones.Fist(Body, isRight: true).z;
                if (metres > near && metres <= far) Assert.Greater(reach, last + 0.05f, $"{metres} m");
                last = reach;
                if (first == 0f) first = reach;
                Vector3 back = bones.Places[Body.Bone("ball_r")], fist = bones.Fist(Body, isRight: true);
                // Asked for alone, without the rest of him, it is in the same place.
                Assert.Less((me.Fist(true, me.Time, new BodyPose(Body.Names.Length)) - me.ToWorld(fist, me.Time)).magnitude, 1e-5f);
                foot ??= back;
                Assert.Less((back - foot.Value).magnitude, 0.035f, $"His back foot stays where he stands, at {metres} m.");
                Assert.IsTrue(Shows(match.Fire.Above, JinwooEffects.Sheet.Thrust));
                // The fire goes the rest of the way. The end of its picture is empty.
                float end = Enumerable.Range(0, match.Fire.Above.Count * 4).Max(i => match.Fire.Above.Corner(i).x);
                Assert.Greater(end, Math.Min(far, metres), $"at {metres} m");
            }
            Assert.AreEqual(JinwooEffects.LungeFist, last - first, 0.05f);
        }

        // ---- when he is seen -----------------------------------------------------------------------------------------------------------

        [Test]
        public void Joins_in_the_middle()
        {
            // Four moves whose cast is known, first seen some ticks after they began.
            foreach (var (slot, move, tick, picture) in new[]
            {
                (AbilitySlot.Q, Move.Q, 49, JinwooEffects.Sheet.Fan), (AbilitySlot.W, Move.W, 4, JinwooEffects.Sheet.Guard),
                (AbilitySlot.E, Move.E, 5, JinwooEffects.Sheet.Dust), (AbilitySlot.R, Move.R, 10, JinwooEffects.Sheet.Ring),
            })
            {
                var match = new Match(100 + tick);
                match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)slot);
                match.Frame();
                HeroActor me = match.On(Me);
                Assert.AreEqual(move, me.Newest.Move);
                Assert.AreEqual(100, me.Newest.Start, 0.001);
                Assert.Less(Apart(me, Moves.Of(move).Far[0], tick), 0.001f, $"{move} is not in the middle");
                Assert.IsTrue(Shows(match.Fire.Below, picture) || Shows(match.Fire.Above, picture), $"{move} without {picture}");
                // What was over by then does not come late.
                Assert.IsFalse(Shows(match.Fire.Above, JinwooEffects.Sheet.Thrust), "a blow that is long over");
            }

            // A windup that began out of sight: only the snapshot tells of it.
            {
                var match = new Match(104);
                match.Heroes[Me] = (0f, 0f, 1_000, new WindupSnapshot(7, Foe, 100, 106));
                match.Frame();
                Assert.AreEqual(100, match.On(Me).Newest.Start, 0.001);
                Assert.Less(Apart(match.On(Me), Moves.Of(Move.BasicRight).Far[0], 4), 0.02f);
            }

            // Q of somebody who comes into sight during it: only its blows are told. With the second one it is known which they are.
            foreach (int[] blows in new[] { new[] { 14, 23, 32, 48 }, new[] { 23, 32, 48 }, new[] { 32, 48 } })
            {
                var match = new Match(100 + blows[0]);
                foreach (int blow in blows) match.Tell(100 + blow, 7, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.Q);
                match.Frame();
                Assert.AreEqual(Move.Q, match.On(Me).Newest.Move);
                foreach (HeroClip clip in new[] { Moves.Of(Move.Q).Far[0] }) Assert.Less(Apart(match.On(Me), clip, 14), 0.02f, "a blow lands");
                match.Until(149);
                Assert.AreEqual(100, match.On(Me).Newest.Start, 0.3, "the cross lands on its tick");
                Assert.IsTrue(Shows(match.Fire.Below, JinwooEffects.Sheet.Fan));
            }

            // Only the dragon is seen leaving.
            {
                var match = new Match(130);
                match.Tell(127, 7, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
                match.Frame();
                Assert.AreEqual(Move.R, match.On(Me).Newest.Move);
                Assert.Less(Apart(match.On(Me), Moves.Of(Move.R).Far[0], 30), 0.001f);
                Assert.IsTrue(Shows(match.Fire.Below, JinwooEffects.Sheet.Drake));
            }

            // Who is found dead lies there already, and who is found stunned does not reel first.
            {
                var match = new Match(200);
                match.Heroes[Me] = (0f, 0f, 0, null);
                match.Frame();
                Assert.Less(Apart(match.On(Me), Moves.Of(Move.Death).Far[0], 48), 0.001f);
            }
            {
                var match = new Match(200) { Own = tick => FakeServer.Own(h => h.Statuses = new[] { new Status(StatusKind.Stun, Foe, 0, 230) }) };
                match.Frame();
                match.Until(202);
                Assert.AreEqual(Move.Stun, match.On(Me).Newest.Move);
                Assert.IsTrue(Shows(match.Fire.Above, JinwooEffects.Sheet.Star));
            }

            // How often a picture is drawn changes nothing.
            {
                var seen = new Match(100);
                seen.Tell(101, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
                seen.Until(121);
                var joined = new Match(121);
                joined.Tell(101, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
                joined.Frame();
                Assert.Less(Apart(seen.On(Me), Moves.Of(Move.R).Far[0], 20), 0.001f);
                Assert.Less(Apart(joined.On(Me), Moves.Of(Move.R).Far[0], 20), 0.001f);
            }
        }

        /// <summary>docs/MUST-HOLD.md, line 2.</summary>
        [Test]
        public void Only_what_the_server_said()
        {
            EffectRow[][] confirmed = { JinwooEffects.BasicHit, JinwooEffects.QHit, JinwooEffects.QHeavy, JinwooEffects.WBlock, JinwooEffects.RHit };

            // He punches, casts everything and stands right before the other, and no hit is ever told.
            var match = new Match(100);
            match.Tell(100, 1, Me, Foe, SimEventKind.AttackStarted);
            match.Tell(106, 1, Me, Foe, SimEventKind.Miss);
            match.Tell(130, 2, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            foreach (int blow in new[] { 5, 14, 23, 32, 48 }) match.Tell(130 + blow, 2, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.Q);
            match.Tell(200, 3, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            match.Tell(203, 4, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            match.Tell(208, 4, Foe, 0, SimEventKind.CastReleased, (int)AbilitySlot.Q);
            match.Tell(220, 5, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
            match.Tell(247, 5, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
            while (match.Now < 300)
            {
                match.Until(match.Now + 0.5);
                foreach (EffectRow[] rows in confirmed) Assert.AreEqual(0, match.Stage.CountOf(rows), $"tick {match.Now}");
                foreach (var picture in new[] { JinwooEffects.Sheet.Burst, JinwooEffects.Sheet.Flash, JinwooEffects.Sheet.Halo, JinwooEffects.Sheet.Star })
                    Assert.IsFalse(Shows(match.Fire.Above, picture), $"{picture} on tick {match.Now}");
                foreach (int id in new[] { Me, Foe })
                {
                    Assert.AreEqual(0f, match.On(id).Lean(out _));
                    Assert.AreEqual(match.On(id).Time, match.On(id).Shown(match.On(id).Time), "a pause without a hit");
                    Assert.Less(match.On(id).PowerFrom, 0);
                    Assert.IsFalse(match.Stage.IsStunned(id));
                }
            }

            // And now the server says so, each time once.
            Says(SimEventKind.AttackStarted, 0, JinwooEffects.BasicHit, 6);
            Says(SimEventKind.CastStarted, AbilitySlot.Q, JinwooEffects.QHit, 5);
            Says(SimEventKind.CastStarted, AbilitySlot.Q, JinwooEffects.QHeavy, 48);
            Says(SimEventKind.CastStarted, AbilitySlot.R, JinwooEffects.RHit, 31);

            void Says(SimEventKind begins, AbilitySlot slot, EffectRow[] rows, int lands)
            {
                foreach (SimEventKind[] word in new[] { new[] { SimEventKind.Damage }, new[] { SimEventKind.ShieldDamaged }, new[] { SimEventKind.ShieldDamaged, SimEventKind.Damage }, new[] { SimEventKind.Executed } })
                {
                    var fight = new Match(99);
                    fight.Tell(100, 9, Me, begins == SimEventKind.AttackStarted ? Foe : 0, begins, (int)slot);
                    foreach (SimEventKind kind in word) fight.Tell(100 + lands, 9, Me, Foe, kind, 50);
                    fight.Until(100 + lands - 0.25);
                    Assert.AreEqual(0, confirmed.Sum(fight.Stage.CountOf), "too early");
                    fight.Until(100 + lands + 0.5);
                    Assert.AreEqual(1, fight.Stage.CountOf(rows), $"{slot} {string.Join("+", word)}");
                    Assert.AreEqual(1, confirmed.Sum(fight.Stage.CountOf), "one hit is one hit");
                    Assert.Greater(Mathf.Abs(fight.On(Foe).Lean(out MapPoint way)), 0.5f);
                    Assert.Greater(way.X, 0.9f, "away from the fist");
                    Assert.AreEqual(0f, fight.On(Me).Lean(out _));
                }
            }

            // A hit that he does not see the source of is nobody's fist.
            var hidden = new Match(100);
            hidden.Tell(100, 9, EntityIds.None, Me, SimEventKind.Damage, 50);
            hidden.Until(101);
            Assert.AreEqual(0, confirmed.Sum(hidden.Stage.CountOf));

            // The perfect block, on the one who blocked. It gives him the burning fists.
            var block = new Match(99);
            block.Tell(100, 9, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            block.Tell(103, 8, Foe, Me, SimEventKind.Blocked, 200);
            block.Until(102.75);
            Assert.AreEqual(0, block.Stage.CountOf(JinwooEffects.WBlock));
            Assert.AreEqual(0f, block.On(Me).Aura());
            block.Until(104);
            Assert.AreEqual(1, block.Stage.CountOf(JinwooEffects.WBlock));
            Assert.AreEqual(Move.Block, block.On(Me).Newest.Move);
            Assert.IsTrue(Shows(block.Fire.Above, JinwooEffects.Sheet.Flash));
            block.Until(150);
            Assert.Greater(block.On(Me).Flame(true), 0.5f);
            Assert.Greater(block.On(Me).Flame(false), 0.5f);
            Assert.AreEqual(0f, block.On(Foe).Flame(true));
            Assert.IsTrue(Shows(block.Fire.Above, JinwooEffects.Sheet.Flame) || Shows(block.Fire.Below, JinwooEffects.Sheet.Flame));
            block.Until(103 + JinwooKit.Hero.W.Guard.Value.BuffTicks + 1);
            Assert.AreEqual(0f, block.On(Me).Flame(true));

            // Stunned: from the server's word on. For others it says no end, so it is the shortest stun there is. The player's own hero has the true one.
            var stun = new Match(99);
            stun.Tell(100, 9, Foe, Me, SimEventKind.StatusApplied, (int)StatusKind.Slow);
            stun.Tell(110, 9, Foe, Me, SimEventKind.StatusApplied, (int)StatusKind.Stun);
            stun.Until(109);
            Assert.IsFalse(stun.Stage.IsStunned(Me));
            stun.Until(112);
            Assert.IsTrue(stun.Stage.IsStunned(Me));
            Assert.AreEqual(Move.Stun, stun.On(Me).Newest.Move);
            stun.Until(110 + HeroStage.ShortestStun + 0.25);
            Assert.IsFalse(stun.Stage.IsStunned(Me));
            Assert.IsFalse(Shows(stun.Fire.Above, JinwooEffects.Sheet.Star));
            stun.Until(132);
            Assert.Less(Apart(stun.On(Me), Moves.Idle, 132 + 17), 0.001f, "he stands up straight again");

            var own = new Match(99) { Own = tick => FakeServer.Own(h => h.Statuses = tick < 130 ? new[] { new Status(StatusKind.Stun, Foe, 0, 130) } : h.Statuses) };
            own.Until(129);
            Assert.IsTrue(own.Stage.IsStunned(Me));
            own.Until(131);
            Assert.IsFalse(own.Stage.IsStunned(Me));
            var shorter = new Match(99) { Own = tick => FakeServer.Own(h => h.Statuses = tick >= 100 && tick < 106 ? new[] { new Status(StatusKind.Stun, Foe, 0, 106) } : h.Statuses) };
            shorter.Tell(100, 9, Foe, Me, SimEventKind.StatusApplied, (int)StatusKind.Stun);
            shorter.Until(105);
            Assert.IsTrue(shorter.Stage.IsStunned(Me));
            shorter.Until(106.25);
            Assert.IsFalse(shorter.Stage.IsStunned(Me), "the true end, not the usual one");
        }

        [Test]
        public void The_shortest_stun_is_that_of_the_rules()
        {
            int shortest = new[] { JinwooKit.Hero, BraumKit.Hero }.SelectMany(h => new[] { h.Q, h.W, h.E, h.R }).Where(a => a != null)
                .SelectMany(a => new[] { a.Strikes?.Status, a.Finisher?.Status, a.Dash?.Hit?.Status }).Where(s => s?.Kind == StatusKind.Stun).Min(s => s.Value.Ticks);
            Assert.AreEqual(shortest, HeroStage.ShortestStun);
        }

        // ---- how moves begin and end ------------------------------------------------------------------------------------------------------

        [Test]
        public void What_is_broken_off_shows_no_blow()
        {
            // A stun in the middle of Q.
            var match = new Match(99);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            match.Tell(120, 7, Me, 0, SimEventKind.CastCancelled, (int)AbilitySlot.Q);
            match.Until(125);
            Assert.Less(Apart(match.On(Me), Moves.Idle, 125 + 17), 0.03f, "he stands again");
            while (match.Now < 155)
            {
                match.Until(match.Now + 0.5);
                Assert.IsFalse(Shows(match.Fire.Below, JinwooEffects.Sheet.Fan) || Shows(match.Fire.Above, JinwooEffects.Sheet.ThrustBig), $"tick {match.Now}");
                Assert.AreEqual(0f, match.On(Me).Flame(true));
            }

            // A windup that is called off. The other fist comes next all the same.
            match.Tell(160, 8, Me, Foe, SimEventKind.AttackStarted);
            match.Tell(163, 8, Me, Foe, SimEventKind.AttackCancelled);
            match.Until(166.5);
            Assert.IsFalse(Shows(match.Fire.Above, JinwooEffects.Sheet.Thrust));
            match.Tell(170, 9, Me, Foe, SimEventKind.AttackStarted);
            match.Tell(176, 9, Me, Foe, SimEventKind.Damage, 100);
            match.Until(176.5);
            Assert.AreEqual(Move.BasicLeft, match.On(Me).Newest.Move);
            Assert.Greater(match.On(Me).Newest.End, 180);
            // He walks off after the blow: his feet do not wait for the end of it.
            for (float x = 0; match.Now < 184; x -= 0.04f)
            {
                match.Heroes[Me] = (x, 0f, 1_000, null);
                match.Until(match.Now + 0.25);
            }
            Assert.Less(match.On(Me).Newest.End, 184);
            Assert.AreEqual(1f, match.On(Me).Walking, 0.01f);
        }

        /// <summary>Only his pose waits on a hit, and it has caught up three ticks later.</summary>
        [Test]
        public void His_pose_waits_on_a_hit_and_catches_up()
        {
            var match = new Match(99);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            match.Tell(148, 7, Me, Foe, SimEventKind.Damage, 200);
            match.Until(150);
            HeroActor me = match.On(Me);
            Assert.AreEqual(150, me.Time, 0.001);
            Assert.AreEqual(148.2, me.Shown(150), 0.05);
            double last = 0;
            for (double t = 147; t < 156; t += 0.1)
            {
                Assert.GreaterOrEqual(me.Shown(t), last, "never back");
                last = me.Shown(t);
            }
            Assert.AreEqual(154, me.Shown(154), 0.001);

            // A word that comes much too late does not stop him any more.
            var late = new Match(110);
            late.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            late.Frame();
            late.Tell(105, 7, Me, Foe, SimEventKind.Damage, 55);
            late.Until(111);
            Assert.AreEqual(late.On(Me).Time, late.On(Me).Shown(late.On(Me).Time));
        }

        [Test]
        public void He_walks_with_his_feet_under_his_fists()
        {
            // He runs north and casts Q to the east: his body stays turned to the east.
            var match = new Match(99);
            for (float y = 0; match.Now < 118; y += 5.5f / 30 / 4)
            {
                match.LooksNorth = match.Now >= 106; // the server turns him with his feet
                if (match.Now == 104) match.Tell(104, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
                match.Heroes[Me] = (0f, y, 1_000, null);
                match.Until(match.Now + 0.25);
            }
            HeroActor me = match.On(Me);
            Assert.AreEqual(1f, me.Walking);
            Assert.AreEqual(1f, me.Facing.X, 0.01f);
            Assert.Less(Apart(me, Moves.Of(Move.Q).Ways[2], me.Time - 104), 0.02f, "north is to the left of east");
            Assert.Greater(Apart(me, Moves.Of(Move.Q).Far[0], me.Time - 104), 0.1f);
        }

        /// <summary>In the windup the rules let him step after his target. Then his legs walk under the punch, and the punch stays what it is.</summary>
        [Test]
        public void His_legs_walk_under_a_punch()
        {
            var still = new Match(99);
            var walks = new Match(99);
            foreach (Match match in new[] { still, walks })
            {
                match.Tell(101, 7, Me, Foe, SimEventKind.AttackStarted);
                for (float x = 0; match.Now < 107; x += match == walks ? 5.5f / 30 / 4 : 0f)
                {
                    match.Heroes[Me] = (x, 0f, 1_000, null);
                    match.Heroes[Foe] = (x + 2f, 0f, 1_000, null);
                    match.Until(match.Now + 0.25);
                }
            }
            Assert.AreEqual(Move.BasicRight, walks.On(Me).Newest.Move);
            Assert.AreEqual(1f, walks.On(Me).Walking);
            BodyPose a = new BodyPose(Body.Names.Length), b = new BodyPose(Body.Names.Length);
            still.On(Me).Read(107, a);
            walks.On(Me).Read(107, b);
            Assert.Less(Turned("upperarm_r"), 0.02f, "the arm strikes");
            Assert.Less(Turned("spine_02"), 0.02f);
            Assert.Greater(Turned("thigh_l") + Turned("thigh_r") + Turned("calf_l") + Turned("calf_r"), 0.2f, "the legs run");

            float Turned(string bone)
            {
                Quaternion p = a.Turns[Body.Bone(bone)], q = b.Turns[Body.Bone(bone)];
                return 1f - Mathf.Abs(p.x * q.x + p.y * q.y + p.z * q.z + p.w * q.w);
            }
        }

        /// <summary>
        /// Ready for T-092 and T-093: a guard that he holds, walks with and that shakes. Its clips do not exist yet, so others stand in for them here.
        /// </summary>
        [Test]
        public void A_guard_can_be_held()
        {
            var body = Body;
            var all = new HeroMoves(Resources.Load<TextAsset>(HeroView.Folder + "moves").bytes, body);
            MoveDef[] table = (MoveDef[])JinwooEffects.Moves.Clone();
            EffectRow[] crescent = { new EffectRow(at: 0f, sheet: JinwooEffects.Sheet.Guard, life: 1f, plane: Plane.Flat, width: 1f, height: 1f, held: true) };
            // A short clip for the arms that go up, so that the held loop shows while the guard of today is still open.
            table[(int)Move.W] = new MoveDef(clips: new[] { "w" }, blend: 0f, hold: "stun", walk: new[] { "run" }, shake: "e", lower: "w_block", rows: crescent, parry: JinwooEffects.WBlock);
            var moves = new JinwooMoves(all, body, table);
            var actor = new HeroActor(body, moves);
            var pose = new HeroPose(Me, Team.Blue, default, new MapPoint(1f, 0f), true);
            actor.Forget(Me);
            actor.Stand(pose, 100, 100);
            Act act = actor.Begin(Move.W, 100, pose.Facing);
            actor.Finish();
            int up = moves.Of(Move.W).Ticks;
            To(100 + up / 2);
            Assert.Less(Apart(actor, all.Clip("w"), up / 2), 0.001f, "arms up");
            To(100 + up + 200);
            Assert.Less(Apart(actor, all.Clip("stun"), 200), 0.001f, "still up");
            actor.Shake(act, actor.Time - 5);
            Assert.Less(Apart(actor, all.Clip("e"), 5), 0.001f, "a shake");
            To(actor.Time + 60);
            Assert.Less(Apart(actor, all.Clip("stun"), 260), 0.001f, "and up again");
            actor.Release(act, actor.Time);
            double down = actor.Time;
            To(down + 5);
            Assert.Less(Apart(actor, all.Clip("w_block"), 5), 0.001f, "arms down");
            actor.Release(act, actor.Time);
            Assert.AreEqual(down, act.Released, "only once");
            To(down + all.Clip("w_block").Ticks + 10);
            Assert.Less(Apart(actor, moves.Idle, actor.Time + 17 * Me), 0.001f, "it is over");

            // In a match: up while the guard is open, a shake for a blow and no other move, down when it is over.
            var match = new Match(99, moves);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            match.Tell(103, 8, Foe, Me, SimEventKind.Blocked, 100);
            match.Until(104);
            Act held = match.On(Me).Newest;
            Assert.AreEqual(Move.W, held.Move);
            Assert.AreEqual(103, held.Shaken, 0.001);
            Assert.AreEqual(1, match.Stage.CountOf(JinwooEffects.WBlock));
            Assert.Greater(match.On(Me).PowerFrom, 0);
            Assert.IsTrue(Shows(match.Fire.Above, JinwooEffects.Sheet.Guard), "round and round while it is held");
            int open = JinwooKit.Hero.W.Guard.Value.WindowTicks;
            match.Until(100 + open + 1);
            Assert.AreEqual(100 + open, held.Released, 0.3);
            Assert.IsFalse(Shows(match.Fire.Above, JinwooEffects.Sheet.Guard));

            void To(double time)
            {
                actor.Stand(pose, time, time);
                actor.Finish();
            }
        }

        /// <summary>What T-089's table needs to know. Nothing plays it yet.</summary>
        [Test]
        public void Every_move_and_hit_can_be_heard_once()
        {
            var match = new Match(99);
            match.Tell(100, 1, Me, Foe, SimEventKind.AttackStarted);
            match.Tell(106, 1, Me, Foe, SimEventKind.Damage, 100);
            match.Tell(130, 2, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            for (int i = 0; i < 5; i++) match.Tell(130 + new[] { 5, 14, 23, 32, 48 }[i], 2, Me, Foe, SimEventKind.Damage, 50);
            match.Tell(200, 3, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            match.Tell(203, 4, Foe, Me, SimEventKind.Blocked, 100);
            match.Tell(230, 5, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            match.Tell(240, 5, Me, 0, SimEventKind.CastCancelled, (int)AbilitySlot.Q);
            match.Tell(240, 6, Foe, Me, SimEventKind.StatusApplied, (int)StatusKind.Stun);
            match.Until(260);
            match.Heroes[Me] = (0f, 0f, 0, null);
            match.Until(270);
            CollectionAssert.AreEqual(new[]
            {
                "Began BasicRight 0", "Hit BasicRight 0", "Began Q 0", "Hit Q 0", "Hit Q 1", "Hit Q 2", "Hit Q 3", "Hit Q 4", "Began W 0", "Blocked Block 0",
                "Began Q 0", "BrokenOff Q 0", "Stunned Stun 0", "Died Death 0",
            }, match.Heard.Where(h => h.HeroId == Me).Select(h => $"{h.Kind} {h.Move} {h.Blow}"));
            Assert.IsTrue(match.Heard.All(h => h.Late < 1.01), "at once");

            var late = new Match(120);
            late.Tell(100, 2, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            late.Frame();
            Assert.AreEqual(20, late.Heard.Single().Late, 0.001);
        }

        [Test]
        public void Three_images_stay_on_the_way_of_the_dash()
        {
            var match = new Match(99);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.E);
            while (match.Now < 106)
            {
                match.Heroes[Me] = ((float)Math.Max(0, Math.Min(4.5, (match.Now - 100) * 4.5 / 7)), 0f, 1_000, null);
                match.Until(match.Now + 0.25);
            }
            HeroActor me = match.On(Me);
            float[] places = JinwooEffects.GhostsAt.Select(at => me.At(100 + at).Place.X).ToArray();
            Assert.AreEqual(0f, places[0], 0.3f);
            Assert.Greater(places[1], places[0] + 1f);
            Assert.Greater(places[2], places[1] + 1f);
            // The streak ends at him, never before him.
            for (int i = 0; i < match.Fire.Below.Count * 4; i++) Assert.Less(match.Fire.Below.Corner(i).x, me.Pose.Position.X + 0.7f);
        }

        /// <summary>Somebody else is drawn a little in the past, and his dash with him. The player's own hero is not.</summary>
        [Test]
        public void His_dash_begins_when_he_is_seen_to_move()
        {
            var match = new Match(99) { Behind = 4 };
            match.Tell(100, 7, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.E);
            match.Tell(100, 8, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            match.Until(102);
            Assert.AreEqual(104, match.On(Foe).Newest.Start, 0.001);
            Assert.AreEqual(100, match.On(Me).Newest.Start, 0.001);
            Assert.AreEqual(0, match.Fire.Below.Count, "no dust before he goes");
            match.Until(105);
            Assert.Greater(match.Fire.Below.Count, 0);
        }

        /// <summary>He went home or came back to life: nobody saw a way, so there is none.</summary>
        [Test]
        public void He_never_was_between_two_places_that_he_jumped_from()
        {
            var match = new Match(99);
            match.Until(103);
            match.Heroes[Me] = (-30f, 0f, 1_000, null);
            match.Until(105);
            for (double time = 99; time <= 105; time += 0.1) Assert.AreEqual(-30f, match.On(Me).At(time).Place.X, 0.001f, $"tick {time}");
            Assert.AreEqual(0f, match.On(Me).Walking);
        }

        /// <summary>He came back to a match that is running: no event tells of the block any more, only his own snapshot of the power.</summary>
        [Test]
        public void His_own_power_is_read_from_the_snapshot()
        {
            int lasts = JinwooKit.Hero.W.Guard.Value.BuffTicks;
            var match = new Match(150) { Own = tick => FakeServer.Own(h => h.DamageBuff = tick < 100 + lasts ? new DamageBuff(1_000, 100 + lasts) : (DamageBuff?)null) };
            match.Until(152);
            Assert.AreEqual(100, match.On(Me).PowerFrom, 0.001);
            Assert.Greater(match.On(Me).Flame(true), 0.5f);
            Assert.AreEqual(0f, match.On(Foe).Flame(true));
            match.Until(100 + lasts + 1);
            Assert.AreEqual(0f, match.On(Me).Flame(true));
        }

        [Test]
        public void Nothing_of_him_is_left_in_the_fog()
        {
            var match = new Match(99);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            match.Tell(148, 7, Me, Foe, SimEventKind.Damage, 200);
            match.Until(149);
            Assert.IsTrue(Shows(match.Fire.Below, JinwooEffects.Sheet.Fan));
            match.Heroes.Remove(Me);
            match.Until(149.25);
            Assert.IsFalse(match.On(Me).IsShown);
            Assert.IsFalse(Shows(match.Fire.Below, JinwooEffects.Sheet.Fan), "his fire betrays him");
            Assert.AreEqual(0, match.Stage.CountOf(JinwooEffects.Q));
            Assert.AreEqual(1, match.Stage.CountOf(JinwooEffects.QHeavy), "what he did to somebody in sight stays");
            // He comes back somewhere else and stands there.
            match.Heroes[Me] = (5f, 5f, 1_000, null);
            match.Until(152);
            Assert.IsNull(match.On(Me).Newest);
            Assert.AreEqual(5f, match.On(Me).At(100).Place.X);
        }

        [Test]
        public void He_falls_and_comes_back_whole()
        {
            var match = new Match(99);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            match.Tell(102, 8, Foe, Me, SimEventKind.Blocked, 100);
            match.Until(120);
            Assert.Greater(match.On(Me).Aura(), 0f);
            match.Heroes[Me] = (0f, 0f, 0, null);
            match.Until(180);
            Assert.AreEqual(Move.Death, match.On(Me).Newest.Move);
            Assert.AreEqual(0f, match.On(Me).Aura(), "the fire goes out");
            Assert.Less(Apart(match.On(Me), Moves.Of(Move.Death).Far[0], 48), 0.001f, "he stays down");
            match.Heroes[Me] = (-20f, 0f, 1_000, null);
            match.Until(190);
            Assert.IsNull(match.On(Me).Newest);
        }

        [Test]
        public void The_winners_celebrate_and_nobody_else()
        {
            var match = new Match(100);
            match.Heroes[Friend] = (0f, 3f, 0, null);
            match.Until(102);
            match.Stage.Finish(null);
            Assert.IsNull(match.On(Me).Newest);
            match.Stage.Finish(Team.Blue);
            match.Stage.Finish(Team.Blue);
            match.Until(118.5);
            Assert.AreEqual(Move.Victory, match.On(Me).Newest.Move);
            Assert.AreEqual(1, match.Stage.CountOf(JinwooEffects.Victory));
            Assert.AreEqual(Move.Death, match.On(Friend).Newest.Move);
            Assert.IsNull(match.On(Foe).Newest);
            match.Until(400);
            Assert.Less(Apart(match.On(Me), Moves.Of(Move.Victory).Far[0], 70), 0.001f, "he holds it");
            Assert.Greater(match.On(Me).Aura(), 0.5f, "and it burns on");
        }

        [Test]
        public void Who_has_no_body_keeps_his_stand_in()
        {
            Assert.IsTrue(HeroView.IsJinwoo(JinwooKit.Hero) && HeroView.IsJinwoo(JinwooKit.Practice));
            Assert.IsFalse(HeroView.IsJinwoo(BraumKit.Hero));
            var match = new Match(99);
            match.Heroes[3] = (1f, 1f, 1_000, null); // the seat without a body
            match.Tell(100, 7, 3, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            match.Tell(105, 7, 3, Foe, SimEventKind.Damage, 50);
            match.Until(106);
            Assert.IsFalse(match.Stage.Has(3));
            Assert.AreEqual(0, match.Fire.Below.Count + match.Fire.Above.Count);
            foreach (int unit in new[] { 0, 7, EntityIds.FirstStructure, EntityIds.FirstMinion }) Assert.IsFalse(match.Stage.Has(unit));
        }

        [Test]
        public void The_sheet_never_overflows()
        {
            var sheet = new EffectSheet("Test", isAbove: true);
            for (int i = 0; i < EffectSheet.Most + 100; i++) sheet.Add(JinwooEffects.Cells[0][0], default, new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f), 1f);
            Assert.AreEqual(EffectSheet.Most, sheet.Count);
            foreach (Rect4[] cells in JinwooEffects.Cells)
                foreach (Rect4 cell in cells) Assert.IsTrue(cell.Left >= 0f && cell.Bottom >= 0f && cell.Right <= 1f && cell.Top <= 1f && cell.Left < cell.Right && cell.Bottom < cell.Top);
        }
    }
}
