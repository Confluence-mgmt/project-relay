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

        private static readonly HeroDef Kit = JinwooKit.Hero;

        // Slower ones, as they were once (relay-1.31). The clips must follow the rules wherever they go, so he is tried with both.
        private static readonly HeroDef SlowKit = KitWith(window: 6, leaps: 6, slides: 18, strikes: 27, free: 45, wide: 2_500);

        private static HeroDef KitWith(int window, int leaps, int slides, int strikes, int free, int wide) => new HeroDef(maxHp: 1_200, speedMmPerSec: 5_500, radiusMm: 500, JinwooKit.Hero.Basic,
            q: JinwooKit.Hero.Q,
            w: new AbilityDef(cooldownTicks: 300, controlTick: 0, guard: new GuardDef(windowTicks: window, halfAngleDegrees: 60, damagePerStep: 75, bonusBpPerStep: 1_000, maxBonusBp: 4_000, buffTicks: 210)),
            e: JinwooKit.Hero.E,
            r: new AbilityDef(cooldownTicks: 1_650, controlTick: free, dash: new DashDef(firstTick: leaps, ticks: slides, distanceMm: 2_000, stopsAtBodies: true),
                shot: new ShotDef(releaseTick: strikes, damage: 300, widthMm: wide, rangeMm: 15_000, speedMmPerSec: 18_000, pierces: false, executeBelowBp: 1_500)));

        private static readonly int Strike = Kit.R.Shot.Value.ReleaseTick;

        private static readonly HeroBody Body = new HeroBody(Resources.Load<TextAsset>(HeroView.Folder + "body").bytes);
        private static readonly JinwooMoves Moves = new JinwooMoves(new HeroMoves(Resources.Load<TextAsset>(HeroView.Folder + "moves").bytes, Body), Body, Kit);
        private static readonly JinwooMoves SlowMoves = new JinwooMoves(new HeroMoves(Resources.Load<TextAsset>(HeroView.Folder + "moves").bytes, Body), Body, SlowKit);

        private static readonly DragonBody Dragon = new DragonBody(Resources.Load<TextAsset>(HeroView.Folder + "dragon").bytes);

        /// <summary>A little match: heroes stand where a test puts them, and events come on their tick. Everybody is drawn on the server's tick.</summary>
        private sealed class Match
        {
            public readonly CastBook Book;
            public readonly HeroStage Stage;
            public readonly HeroFire Fire;
            public readonly Dictionary<int, (float X, float Y, int Hp, WindupSnapshot? Windup)> Heroes = new Dictionary<int, (float, float, int, WindupSnapshot?)>();
            private readonly List<HeroPose> poses = new List<HeroPose>();
            private readonly List<CombatEventMessage> waiting = new List<CombatEventMessage>();
            public Func<int, OwnSnapshot> Own;
            public readonly HashSet<int> Blocking = new HashSet<int>(); // whose arms are up, says every snapshot
            public bool LooksNorth; // the first hero, who else looks east
            public readonly List<HeroCue> Heard = new List<HeroCue>();
            public double Now, Behind; // how far in the past the others are drawn

            public Match(double now, JinwooMoves moves = null)
            {
                moves ??= Moves;
                Book = new CastBook(_ => true, _ => moves.Kit);
                Stage = new HeroStage(Body, moves, seat => seat != 2);
                Now = now;
                Fire = new HeroFire(Stage, Body.Names.Length, Dragon.Length);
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
                HeroSnapshot[] heroes = Heroes.OrderBy(h => h.Key).Select(h => FakeServer.Hero(h.Key, (int)(h.Value.X * 1000), (int)(h.Value.Y * 1000), h.Value.Hp, faceX: h.Key == Foe ? -1 : LooksNorth ? 0 : 1, faceY: h.Key == Me && LooksNorth ? 1 : 0, windup: h.Value.Windup, isBlocking: Blocking.Contains(h.Key))).ToArray();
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
            HeroDef kit = Kit;
            Assert.AreEqual(kit.Q.ControlTick, Moves.Of(Move.Q).Ticks);
            Assert.AreEqual(kit.R.ControlTick, Moves.Of(Move.R).Ticks);
            Assert.AreEqual(kit.R.Shot.Value.ReleaseTick, JinwooEffects.DragonFree);
            Assert.AreEqual(kit.R.Shot.Value.SpeedMmPerSec / 1000f, JinwooEffects.DragonSpeed);
            Assert.Less(Moves.Of(Move.W).Ticks, kit.W.Guard.Value.WindowTicks);
            Assert.AreEqual(kit.Basic.WindupTicks, Moves.Of(Move.BasicLeft).Hits.Single().Tick);
            int[] blows = Enumerable.Range(0, kit.Q.ControlTick).Where(t => kit.Q.Strikes.Value.LandsOn(t) || kit.Q.Finisher.Value.LandsOn(t)).ToArray();
            CollectionAssert.AreEqual(blows, Moves.Of(Move.Q).Hits.Select(h => (int)h.Tick));
            Assert.IsTrue(Moves.Of(Move.Q).IsLast(4) && !Moves.Of(Move.Q).IsLast(3));
            Assert.AreEqual(kit.SpeedMmPerSec / 1000f / Simulation.TicksPerSecond, Moves.Run.MetresPerTick, 0.002f);
            foreach (HeroClip way in Moves.Of(Move.Q).Ways) Assert.AreEqual(kit.Q.ControlTick, way.Ticks);
        }

        /// <summary>In the windup the rules let him step after his target. Then his legs step under the punch, and the punch stays what it is.</summary>
        [Test]
        public void He_steps_under_his_punch_and_the_fire_reaches_the_target()
        {
            float stands = 0f;
            foreach (float walks in new[] { 0f, 0.5f, 1.1f, 2f })
                foreach (float metres in new[] { 1.2f, JinwooEffects.StepFar, 7f })
                {
                    var match = new Match(99);
                    match.Tell(100, 7, Me, Foe, SimEventKind.AttackStarted);
                    // Both go east, he as far as he walks in the six ticks of the windup.
                    while (match.Now < 106)
                    {
                        float x = walks * (float)Math.Max(0, match.Now - 100) / 6f;
                        match.Heroes[Me] = (x, 0f, 1_000, null);
                        match.Heroes[Foe] = (x + metres, 0f, 1_000, null);
                        match.Until(match.Now + 0.25);
                    }
                    HeroActor me = match.On(Me);
                    string about = $"{walks} m walked, target at {metres} m";
                    Assert.AreEqual(Move.BasicRight, me.Newest.Move);
                    Assert.AreEqual(Math.Min(JinwooEffects.StepWalk, walks), me.Newest.Stepped, 0.2f, about);
                    Assert.AreEqual(Math.Min(JinwooEffects.StepFar, Math.Max(JinwooEffects.StepNear, metres)), me.Newest.Metres, 0.02f, about);
                    BonePlaces bones = me.Bones(me.Time, new BodyPose(Body.Names.Length));
                    Vector3 fist = bones.Fist(Body, isRight: true);
                    if (walks == 0f) stands = fist.z;
                    Assert.AreEqual(stands, fist.z, 0.12f, about);
                    // Asked for alone, without the rest of him, it is in the same place.
                    Assert.Less((me.Fist(true, me.Time, new BodyPose(Body.Names.Length)) - me.ToWorld(fist, me.Time)).magnitude, 1e-5f);
                    if (walks >= 1.1f) Assert.Less(Apart(me, Moves.Of(Move.BasicRight).Far[1], 6), 0.12f, about);
                    // The fire goes the rest of the way. The end of its picture is empty.
                    float end = Enumerable.Range(0, match.Fire.Above.Count * 4).Max(i => match.Fire.Above.Corner(i).x) - me.Pose.Position.X;
                    Assert.Greater(end, Math.Min(JinwooEffects.StepFar, metres), about);
                }
        }

        // ---- when he is seen -----------------------------------------------------------------------------------------------------------

        [Test]
        public void Joins_in_the_middle()
        {
            // Four moves whose cast is known, first seen some ticks after they began.
            foreach (var (slot, move, tick, picture) in new[]
            {
                (AbilitySlot.Q, Move.Q, 49, JinwooEffects.Sheet.Fan), (AbilitySlot.W, Move.W, 4, JinwooEffects.Sheet.Shield),
                (AbilitySlot.E, Move.E, 5, JinwooEffects.Sheet.Dust), (AbilitySlot.R, Move.R, 8, JinwooEffects.Sheet.Ring),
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
                match.Heroes[Foe] = (50f, 0f, 1_000, null);
                match.Frame();
                Assert.AreEqual(Move.R, match.On(Me).Newest.Move);
                Assert.Less(Apart(match.On(Me), Moves.Of(Move.R).Far[0], Strike + 3), 0.001f);
                Assert.IsTrue(match.Fire.DragonOf(0).IsShown);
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
                seen.Until(111);
                var joined = new Match(111);
                joined.Tell(101, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
                joined.Frame();
                Assert.Less(Apart(seen.On(Me), Moves.Of(Move.R).Far[0], 10), 0.001f);
                Assert.Less(Apart(joined.On(Me), Moves.Of(Move.R).Far[0], 10), 0.001f);
            }
        }

        /// <summary>docs/MUST-HOLD.md, line 2.</summary>
        [Test]
        public void Only_what_the_server_said()
        {
            EffectRow[][] confirmed = { JinwooEffects.BasicHit, JinwooEffects.QHit, JinwooEffects.QHeavy, JinwooEffects.WParry, JinwooEffects.RHit };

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
            match.Tell(220 + Strike, 5, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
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
            Says(SimEventKind.CastStarted, AbilitySlot.R, JinwooEffects.RHit, 16);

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
            Assert.AreEqual(0, block.Stage.CountOf(JinwooEffects.WParry));
            Assert.AreEqual(0f, block.On(Me).Aura());
            block.Until(104);
            Assert.AreEqual(1, block.Stage.CountOf(JinwooEffects.WParry));
            Assert.AreEqual(Move.W, block.On(Me).Newest.Move);
            Assert.AreEqual(1, block.On(Me).Newest.Parries);
            Assert.IsTrue(Shows(block.Fire.Above, JinwooEffects.Sheet.Flash));
            block.Until(150);
            Assert.Greater(block.On(Me).Flame(true), 0.5f);
            Assert.Greater(block.On(Me).Flame(false), 0.5f);
            Assert.AreEqual(0f, block.On(Foe).Flame(true));
            Assert.IsTrue(Shows(block.Fire.Above, JinwooEffects.Sheet.Flame) || Shows(block.Fire.Below, JinwooEffects.Sheet.Flame));
            block.Until(103 + Kit.W.Guard.Value.BuffTicks + 1);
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

        /// <summary>Stretched clips are for a change of a tick or two. More than that is slow to look at and wants a new clip.</summary>
        [Test]
        public void The_clips_were_drawn_for_the_rules_as_they_are()
        {
            var kick = Kit.R;
            Assert.AreEqual(new float[] { kick.Dash.Value.FirstTick, kick.Shot.Value.ReleaseTick, kick.ControlTick }, Moves.Of(Move.R).Def.Marks);
            Assert.IsTrue(Kit.W.Guard.Value.IsHeld);
            Assert.AreEqual(75, Kit.W.Guard.Value.WindowTicks);
        }

        /// <summary>The clip of the kick, its fire and its dragon are stretched between their marks: he leaves the ground, strikes and is free when the rules say so.</summary>
        [Test]
        public void He_strikes_when_the_rules_strike([Values] bool isSlow)
        {
            JinwooMoves moves = isSlow ? SlowMoves : Moves;
            AbilityDef kick = moves.Kit.R;
            MoveClips clips = moves.Of(Move.R);
            int leaps = kick.Dash.Value.FirstTick, strikes = kick.Shot.Value.ReleaseTick;
            float[] marks = clips.Def.Marks;
            Assert.AreEqual(marks[0], clips.ToClip(leaps), 1e-4);
            Assert.AreEqual(marks[1], clips.ToClip(strikes), 1e-4);
            Assert.AreEqual(marks[2], clips.ToClip(kick.ControlTick), 1e-4);
            Assert.AreEqual(JinwooEffects.DragonFree, marks[1]);
            for (double tick = -2; tick < 60; tick += 0.7) Assert.AreEqual(tick, clips.ToRule(clips.ToClip(tick)), 1e-3);
            for (double tick = 0; tick < 60; tick += 0.7) if (!isSlow) Assert.AreEqual(tick, clips.ToClip(tick), 1e-4, "nothing is stretched");

            var match = new Match(99, moves);
            match.Heroes[Foe] = (90f, 0f, 1_000, null);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
            match.Tell(100 + strikes, 7, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
            float highest = 0f;
            while (match.Now < 100 + strikes - 0.5)
            {
                match.Until(match.Now + 0.5);
                float pelvis = match.On(Me).Bones(match.On(Me).Time, new BodyPose(Body.Names.Length)).Places[Body.Pelvis].y;
                highest = Math.Max(highest, pelvis);
                if (match.Now < 100 + leaps - 0.5) Assert.Less(pelvis, 1.2f, $"on the ground on tick {match.Now}");
                Assert.IsFalse(Shows(match.Fire.Below, JinwooEffects.Sheet.Crack), "the stone breaks under the heel, not before");
                if (match.Now > 100) Assert.IsTrue(match.Fire.DragonOf(0).IsShown, $"tick {match.Now}");
            }
            Assert.Greater(highest, 2f);
            match.Until(100 + strikes + 0.5);
            Assert.Less(Apart(match.On(Me), clips.Far[0], clips.ToClip(strikes + 0.5)), 0.001f);
            Assert.Less(match.On(Me).Bones(match.On(Me).Time, new BodyPose(Body.Names.Length)).Places[Body.Bone("foot_r")].y, 0.5f, "the heel is down");
            Assert.IsTrue(Shows(match.Fire.Below, JinwooEffects.Sheet.Crack));
            Assert.Greater(match.On(Me).Aura(), 1.4f, "he burns brightest now");
            match.Until(100 + strikes + 4);
            Assert.Greater(match.Fire.DragonOf(0).HeadPlace.x, 1.5f);
            Assert.AreEqual(100 + kick.ControlTick, match.On(Me).Newest.End, 0.001);
            EffectRow crack = JinwooEffects.R.Last(row => row.Sheet == JinwooEffects.Sheet.Crack);
            match.Until(99 + strikes + crack.At - marks[1] + crack.Life);
            Assert.IsTrue(Shows(match.Fire.Below, JinwooEffects.Sheet.Crack), "the broken stone stays as long as it should");

            // Who comes into sight with the shot in the air is seen where he is by then.
            var late = new Match(100 + strikes + 3, moves);
            late.Heroes[Foe] = (90f, 0f, 1_000, null);
            late.Tell(100 + strikes, 7, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
            late.Frame();
            Assert.Less(Apart(late.On(Me), clips.Far[0], clips.ToClip(late.On(Me).Time - 100)), 0.001f);
        }

        /// <summary>Slow or fast, the dragon winds round him as he slides, and the fire of his heel is there while the leg comes down.</summary>
        [Test]
        public void The_dragon_and_the_fire_keep_time_with_him()
        {
            var seen = new List<(Vector3 Head, float Grown, bool Burns)>[] { Watch(Moves), Watch(SlowMoves) };
            for (int i = 0; i < seen[0].Count; i++)
            {
                Assert.Less((seen[0][i].Head - seen[1][i].Head).magnitude, 0.35f, $"look {i}");
                Assert.AreEqual(seen[0][i].Grown, seen[1][i].Grown, 0.03f, $"look {i}");
                Assert.AreEqual(i == 3, seen[0][i].Burns, $"look {i}");
                Assert.AreEqual(i == 3, seen[1][i].Burns, $"look {i}");
            }

            List<(Vector3, float, bool)> Watch(JinwooMoves moves)
            {
                AbilityDef kick = moves.Kit.R;
                DashDef slide = kick.Dash.Value;
                int strikes = kick.Shot.Value.ReleaseTick;
                var match = new Match(99, moves);
                match.Heroes[Foe] = (90f, 0f, 1_000, null);
                match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
                match.Tell(100 + strikes, 7, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
                var looks = new List<(Vector3, float, bool)>();
                foreach (double clipTick in new[] { 4, 6, 8.5, 11.5, 18 })
                {
                    double when = Math.Round((100 + moves.Of(Move.R).ToRule(clipTick)) * 4) / 4;
                    while (match.Now < when)
                    {
                        match.Heroes[Me] = (2f * Mathf.Clamp01((float)(match.Now + 0.25 - 100 - slide.FirstTick) / slide.Ticks), 0f, 1_000, null);
                        match.Until(match.Now + 0.25);
                    }
                    DragonShape dragon = match.Fire.DragonOf(0);
                    Vector3 he = new Vector3(match.On(Me).Pose.Position.X, 0f, 0f);
                    // Once it is out it flies as fast as the shot, however long he took.
                    looks.Add((clipTick > 12 ? default : dragon.HeadPlace - he, clipTick > 12 ? 1f : dragon.Grown / moves.Kit.R.Shot.Value.WidthMm * 2_500f, Shows(match.Fire.Above, JinwooEffects.Sheet.Trail) || Shows(match.Fire.Below, JinwooEffects.Sheet.Trail)));
                }
                return looks;
            }
        }

        /// <summary>With a short window his arms go up and come down again, and a blow in it is stopped all the same.</summary>
        [Test]
        public void A_short_guard_goes_up_and_down()
        {
            var match = new Match(99, SlowMoves);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            match.Tell(104, 8, Foe, Me, SimEventKind.Blocked, 100);
            match.Until(105);
            Act guard = match.On(Me).Newest;
            Assert.AreEqual(Move.W, guard.Move);
            Assert.AreEqual(1, guard.Parries);
            Assert.AreEqual(1, match.Stage.CountOf(JinwooEffects.WParry));
            BonePlaces up = match.On(Me).Bones(match.On(Me).Time, new BodyPose(Body.Names.Length));
            foreach (bool isRight in new[] { false, true }) Assert.Greater(up.Fist(Body, isRight).y, 1.3f, "both fists in front of his face");
            match.Until(108);
            Assert.AreEqual(106, guard.Released, 0.3);
            match.Until(125);
            Assert.Less(Apart(match.On(Me), Moves.Idle, match.On(Me).Time + 17), 0.001f);
            Assert.AreSame(guard, match.On(Me).Newest);
        }

        /// <summary>A parry shakes his arms and chest. His legs go on walking.</summary>
        [Test]
        public void A_parry_leaves_his_legs_alone()
        {
            var calm = new Match(99);
            var hit = new Match(99);
            calm.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            hit.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            hit.Tell(120, 8, Foe, Me, SimEventKind.Blocked, 100);
            BodyPose calmPose = new BodyPose(Body.Names.Length), hitPose = new BodyPose(Body.Names.Length);
            float arms = 0f;
            for (float y = 0; hit.Now < 130; y += 2.75f / 30 / 4)
            {
                calm.Heroes[Me] = hit.Heroes[Me] = (0f, y, 1_000, null);
                calm.Until(calm.Now + 0.25);
                hit.Until(hit.Now + 0.25);
                if (hit.Now < 120) continue;
                // A blow holds him for a moment, so the calm one is looked at as he was then.
                double shown = hit.On(Me).Shown(hit.Now);
                calm.On(Me).Read(shown, calmPose);
                hit.On(Me).Read(hit.Now, hitPose);
                for (int i = 0; i < Body.Names.Length; i++)
                {
                    float turned = Turned(calmPose.Turns[i], hitPose.Turns[i]);
                    if (Moves.LowerBody[i]) Assert.Less(turned, 0.002f, $"{Body.Names[i]} on tick {hit.Now}");
                    else arms = Math.Max(arms, turned);
                }
            }
            Assert.Greater(arms, 0.002f, "the arms shake");

            float Turned(Quaternion a, Quaternion b) => 1f - Mathf.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w);
        }

        /// <summary>He is slow behind his arms, and his feet go exactly as slowly as the rules let him. The clip was drawn for another speed.</summary>
        [Test]
        public void His_feet_stand_still_when_he_walks_behind_his_arms([Values(1f, 0.6f)] float slowed)
        {
            AbilityDef rules = Kit.W;
            float metres = Kit.SpeedMmPerSec / 1000f * rules.WalkingBp / 10_000f / Simulation.TicksPerSecond;
            Assert.AreEqual(2.75f, metres * Simulation.TicksPerSecond, 0.5f, "for another speed draw another walk");
            metres *= slowed;
            var match = new Match(99);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            BodyPose pose = new BodyPose(Body.Names.Length);
            var last = new Vector3[2];
            float slid = 0f, stood = 0f, lowest = 1f;
            for (float x = 0; match.Now < 190; x += metres / 4)
            {
                match.Heroes[Me] = (x, 0f, 1_000, null);
                match.Until(match.Now + 0.25);
                HeroActor he = match.On(Me);
                BonePlaces bones = he.Bones(he.Time, pose);
                int feet = 0;
                for (int foot = 0; foot < 2; foot++)
                {
                    // He looks east, which is ahead for him.
                    Vector3 ball = bones.Places[foot == 0 ? Moves.LeftBall : Moves.RightBall], place = new Vector3(he.Pose.Position.X + ball.z, ball.y, -ball.x);
                    if (match.Now > 125 && match.Now < 175 && ball.y < 0.045f && last[foot].y < 0.045f)
                    {
                        slid += Mathf.Abs(place.x - last[foot].x);
                        feet++;
                    }
                    if (match.Now > 104) lowest = Math.Min(lowest, ball.y);
                    last[foot] = place;
                }
                if (feet > 0) stood += metres / 4;
            }
            Assert.Greater(stood, 1f);
            Assert.Less(slid, stood * 0.12f, $"slides {slid} of {stood} metres");
            Assert.Greater(lowest, 0f, "nor do they go into the ground, not even when his arms come down");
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

        /// <summary>His arms go up, stay up, shake for each blow and go down when the guard is over. His body stays turned to where he aimed (ruling R109).</summary>
        [Test]
        public void He_holds_his_guard()
        {
            MoveClips guard = Moves.Of(Move.W);
            int open = Kit.W.Guard.Value.WindowTicks;
            var match = new Match(99);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            match.Tell(130, 8, Foe, Me, SimEventKind.Blocked, 100);
            match.Tell(140, 9, Foe, Me, SimEventKind.Blocked, 100);
            match.Until(104);
            Act held = match.On(Me).Newest;
            Assert.Less(Apart(match.On(Me), guard.Far[0], 4), 0.001f, "arms up");
            match.Until(120);
            Assert.Less(Apart(match.On(Me), guard.Hold, 20 - guard.Ticks), 0.001f, "they stay up");
            Assert.IsTrue(Shows(match.Fire.Above, JinwooEffects.Sheet.Shield));
            Assert.AreEqual(0, match.Stage.CountOf(JinwooEffects.WParry));

            match.Until(133);
            Assert.AreEqual(1, held.Parries);
            Assert.Greater(Apart(match.On(Me), guard.Hold, 33 - guard.Ticks), 0.01f, "a shake");
            float first = Widest(JinwooEffects.Sheet.Halo);
            match.Until(139);
            Assert.Less(Apart(match.On(Me), guard.Hold, 39 - guard.Ticks), 0.001f, "and still");
            match.Until(143);
            Assert.AreEqual(2, held.Parries);
            Assert.Less(Widest(JinwooEffects.Sheet.Halo), first * 0.9f, "the next ones are smaller, so that his arms stay in sight");
            Assert.AreSame(held, match.On(Me).Newest, "a blow does not end it");

            match.Until(100 + open + 5);
            Assert.AreEqual(100 + open, held.Released, 0.3);
            Assert.Less(Apart(match.On(Me), guard.Lower, match.On(Me).Time - held.Released), 0.001f, "arms down");
            Assert.IsFalse(Shows(match.Fire.Above, JinwooEffects.Sheet.Shield));
            match.Until(100 + open + 20);
            Assert.Less(Apart(match.On(Me), Moves.Idle, match.On(Me).Time + 17), 0.001f, "it is over");

            // He walks north behind it and keeps looking east: north is to his left.
            var walks = new Match(99);
            walks.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            for (float y = 0; walks.Now < 130; y += 2.75f / 30 / 4)
            {
                walks.LooksNorth = walks.Now >= 104;
                walks.Heroes[Me] = (0f, y, 1_000, null);
                walks.Until(walks.Now + 0.25);
            }
            Assert.AreEqual(1f, walks.On(Me).Facing.X, 0.01f);
            Assert.AreEqual(1f, walks.On(Me).Walking);
            float least = Enumerable.Range(0, guard.Walk[2].Ticks * 4).Min(i => Apart(walks.On(Me), guard.Walk[2], i / 4.0));
            Assert.Less(least, 0.03f, "the clip for walking to his left");

            // It ends early when the server says so, and a stun ends it at once.
            var cut = new Match(99);
            cut.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            cut.Tell(120, 7, Me, 0, SimEventKind.CastCancelled, (int)AbilitySlot.W);
            cut.Until(121);
            Assert.AreEqual(120, cut.On(Me).Newest.Released, 0.3);

            // Who comes into sight behind his arms is seen behind his arms, from the first blow that he stops.
            var joined = new Match(150);
            joined.Blocking.Add(Me);
            joined.Tell(150, 8, Foe, Me, SimEventKind.Blocked, 100);
            joined.Frame();
            joined.Until(160);
            Assert.AreEqual(Move.W, joined.On(Me).Newest.Move);
            Assert.Less(Apart(joined.On(Me), guard.Hold, 10), 0.001f);

            // And without any blow: every snapshot says that they are up. Longer than a whole block nobody can hold them, but nobody knows since when either.
            var quiet = new Match(150);
            quiet.Blocking.Add(Me);
            quiet.Frame();
            Assert.AreEqual(Move.W, quiet.On(Me).Newest.Move);
            Assert.Less(Apart(quiet.On(Me), guard.Hold, 0), 0.001f, "up at once, he does not raise them now");
            Assert.IsTrue(Shows(quiet.Fire.Above, JinwooEffects.Sheet.Shield));
            quiet.Until(170);
            Assert.Less(Apart(quiet.On(Me), guard.Hold, 20), 0.001f);
            quiet.Blocking.Clear();
            quiet.Until(172);
            Assert.AreEqual(171, quiet.On(Me).Newest.Released, 1.1, "the bit is gone, so they come down");
            quiet.Until(190);
            Assert.Less(Apart(quiet.On(Me), Moves.Idle, quiet.On(Me).Time + 17), 0.001f);

            // The snapshots are a little behind the end. That does not put them up again.
            var over = new Match(99);
            over.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            over.Blocking.Add(Me);
            over.Until(100 + open + 4);
            Act only = over.On(Me).Newest;
            over.Blocking.Clear();
            over.Until(100 + open + 20);
            Assert.AreSame(only, over.On(Me).Newest);

            float Widest(JinwooEffects.Sheet picture)
            {
                Rect4[] cells = JinwooEffects.Cells[(int)picture];
                float most = 0f;
                for (int i = 0; i < match.Fire.Above.Count * 4; i += 4)
                    if (cells.Any(c => Mathf.Abs(c.Left - match.Fire.Above.Picture(i).x) < 1e-6f && Mathf.Abs(c.Bottom - match.Fire.Above.Picture(i).y) < 1e-6f))
                        most = Math.Max(most, (match.Fire.Above.Corner(i + 3) - match.Fire.Above.Corner(i)).magnitude);
                return most;
            }
        }

        /// <summary>What is not drawn is not hit, and what is drawn wide is hit wide, whatever width the rules have.</summary>
        [Test]
        public void The_head_of_the_dragon_is_as_wide_as_the_shot([Values] bool isSlow)
        {
            HeroDef kit = isSlow ? SlowKit : Kit;
            var match = new Match(99, isSlow ? SlowMoves : Moves);
            match.Heroes[Foe] = (90f, 0f, 1_000, null);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
            match.Tell(100 + kit.R.Shot.Value.ReleaseTick, 7, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
            match.Until(100 + kit.R.Shot.Value.ReleaseTick + 15);
            DragonShape dragon = match.Fire.DragonOf(0);
            float[] sides = Enumerable.Range(0, Dragon.CornerCount).Select(i => Dragon.Corner(i, dragon).z).ToArray();
            float wide = kit.R.Shot.Value.WidthMm / 1000f, head = 2f * Enumerable.Range(0, sides.Length).Where(Dragon.IsHead).Max(i => Mathf.Abs(sides[i]));
            Assert.LessOrEqual(head, wide);
            Assert.Greater(head, 0.8f * wide);
            Assert.LessOrEqual(2f * sides.Max(z => Mathf.Abs(z)), wide * 1.25f, "the body behind it hits nobody and waves a little");
        }

        /// <summary>It wakes with the kick, but it only flies when the server has let it go, and then its nose is where the match has the shot.</summary>
        [Test]
        public void The_dragon_winds_round_him_and_flies_with_the_shot()
        {
            var match = new Match(99);
            match.Heroes[Foe] = (90f, 0f, 1_000, null);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
            match.Tell(100 + Strike, 7, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
            DragonShape dragon = match.Fire.DragonOf(0);
            for (int tick = 101; tick < 100 + Strike; tick++)
            {
                match.Until(tick);
                Assert.IsTrue(dragon.IsShown);
                Assert.Less(Nose().magnitude, 4.5f, $"round him on tick {tick}");
                Assert.LessOrEqual(dragon.Cover, JinwooEffects.DragonCover / 2f, "he stays in sight");
            }
            match.Until(100 + Strike - 0.25);
            Assert.Less(Nose().y, 0.3f, "into the ground under his heel");
            float last = 0f;
            for (int age = 3; age < 24; age++)
            {
                match.Until(100 + Strike + age);
                float shot = match.Book.Shots.Single().PositionAt(match.Now).X;
                Assert.AreEqual(shot + JinwooEffects.DragonAhead, Nose().x, 0.45f, $"{age} ticks after the shot");
                Assert.AreEqual(JinwooEffects.DragonHeight, Nose().y, 0.5f);
                Assert.Greater(dragon.Length, last - 0.01f);
                Assert.Greater(dragon.HeadUp.y, 0.7f, "its head is not upside down");
                Assert.Less(dragon.HeadRight.z, -0.7f, "east is ahead, so south is to its right");
                Assert.IsTrue(Shows(match.Fire.Below, JinwooEffects.Sheet.Flame), "fire streams off its back");
                last = dragon.Length;
            }
            Assert.AreEqual(Dragon.Length * dragon.Grown, last, 0.01f, "it is all out");
            // Its body is where its head has been: no slice is further from the next than the way is long.
            for (int i = 1; i < DragonShape.Slices; i++)
            {
                Vector3 step = new Vector3(dragon.Middle[i].x - dragon.Middle[i - 1].x, dragon.Middle[i].y - dragon.Middle[i - 1].y, dragon.Middle[i].z - dragon.Middle[i - 1].z);
                Assert.Less(step.magnitude, 0.25f);
            }
            // 15 metres, then it burns out and does not come back.
            match.Until(100 + Strike + 25.5);
            Assert.Less(dragon.Strength, 0.95f);
            Assert.Greater(dragon.Strength, 0f);
            for (int i = 0; i < 40; i++)
            {
                match.Until(match.Now + 1);
                if (match.Now > 100 + Strike + 29) Assert.IsFalse(dragon.IsShown);
            }

            // It hits somebody at once. Then it is gone, and the coil round him does not come back.
            var near = new Match(99);
            near.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
            near.Tell(100 + Strike, 7, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
            near.Tell(100 + Strike, 7, Me, Foe, SimEventKind.Damage, 300);
            near.Until(100 + Strike + 1);
            Assert.IsTrue(near.Fire.DragonOf(0).IsShown);
            near.Until(100 + Strike + 1.25 + JinwooEffects.DragonFade);
            for (; near.Now < 130; near.Until(near.Now + 0.25)) Assert.IsFalse(near.Fire.DragonOf(0).IsShown, $"tick {near.Now}");

            // Never on a guess: without the server's shot it stays in the ground and burns out. So it does when the kick is broken off.
            foreach (bool isCut in new[] { false, true })
            {
                var alone = new Match(99);
                alone.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
                if (isCut) alone.Tell(106, 7, Me, 0, SimEventKind.CastCancelled, (int)AbilitySlot.R);
                float most = 0f;
                while (alone.Now < 125)
                {
                    alone.Until(alone.Now + 0.5);
                    if (!alone.Fire.DragonOf(0).IsShown) continue;
                    Assert.IsTrue(!isCut || alone.Now < 110, "it is gone soon after");
                    for (int i = 0; i < Dragon.CornerCount; i += 97) most = Math.Max(most, Dragon.Corner(i, alone.Fire.DragonOf(0)).x);
                }
                Assert.Less(most, 5f, "it never flew");
                Assert.IsFalse(alone.Fire.DragonOf(0).IsShown);
            }

            // Out of the fog: only the part that flies is seen, and it tells nothing of where he stood before.
            var hidden = new Match(99);
            hidden.Tell(100, 7, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
            hidden.Tell(100 + Strike, 7, Foe, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
            hidden.Until(101 + Strike);
            hidden.Heroes.Remove(Foe);
            hidden.Until(106 + Strike);
            Assert.IsTrue(hidden.Fire.DragonOf(3).IsShown);
            for (int i = 0; i < Dragon.CornerCount; i += 31) Assert.Less(Dragon.Corner(i, hidden.Fire.DragonOf(3)).x, 3.5f, "nothing behind the place where it came out");

            Vector3 Nose()
            {
                Vector3 ahead = Vector3.Cross(dragon.HeadRight, dragon.HeadUp);
                return dragon.HeadPlace + ahead * ((DragonShape.Head - 0.42f) * dragon.Grown);
            }
        }

        [Test]
        public void His_shadow_stays_on_the_ground_while_he_leaps()
        {
            var match = new Match(99);
            match.Tell(100, 7, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.R);
            match.Until(101);
            Assert.IsFalse(Shows(match.Fire.Below, JinwooEffects.Sheet.Shade));
            match.Until(107);
            Assert.Greater(match.On(Me).Bones(match.On(Me).Time, new BodyPose(Body.Names.Length)).Places[Body.Pelvis].y, 1.8f, "he is up");
            Assert.IsTrue(Shows(match.Fire.Below, JinwooEffects.Sheet.Shade));
            match.Until(118);
            Assert.IsFalse(Shows(match.Fire.Below, JinwooEffects.Sheet.Shade));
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
                "Began BasicRight 0", "Hit BasicRight 0", "Began Q 0", "Hit Q 0", "Hit Q 1", "Hit Q 2", "Hit Q 3", "Hit Q 4", "Began W 0", "Blocked W 0",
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
            int lasts = Kit.W.Guard.Value.BuffTicks;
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
