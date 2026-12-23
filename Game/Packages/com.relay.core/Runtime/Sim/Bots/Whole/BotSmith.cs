using System;

namespace Relay.Sim
{
    /// <summary>
    /// What a bot knows of the Smith's habits: when he comes and when he strikes. Every player learns that in two matches, and the clock at the top shows it.
    /// </summary>
    internal static class BotSmith
    {
        public const int ReadyPercent = 50;

        /// <summary>The visit that runs, comes next or was the last one, 0 to 3. It changes when he is gone.</summary>
        public static int VisitAt(int tick) => SmithClock.VisitAt(tick + SmithClock.PeriodTicks - SmithClock.StayTicks);

        /// <summary>Counted from his coming, so below zero before it.</summary>
        public static int AgeAt(int tick) => tick - SmithClock.SpawnOf(VisitAt(tick));

        /// <summary>The next tick on which a strike leaves him, if he still stands. Null after the last one.</summary>
        public static int? NextStrike(int tick)
        {
            int age = AgeAt(tick);
            for (int at = SmithClock.FirstStrike; at <= SmithClock.LastStrike; at += SmithClock.WindupPeriod)
                if (at > age) return tick + at - age;
            return null;
        }

        public static int StrikesLeft(int tick)
        {
            int left = 0, age = AgeAt(tick);
            for (int at = SmithClock.FirstStrike; at <= SmithClock.LastStrike; at += SmithClock.WindupPeriod)
                if (at > age) left++;
            return left;
        }

        /// <summary>Until his wave has come this far.</summary>
        public static int FlightTicks(int distanceMm, int radiusMm) =>
            Math.Max(0, distanceMm - SmithWaves.Strike.WidthMm / 2 - radiusMm) * Simulation.TicksPerSecond / SmithWaves.Strike.SpeedMmPerSec;

        /// <summary>A guard that is up when this strike comes. Null without one.</summary>
        public static AbilitySlot? GuardFor(BotScene scene, int pressTick)
        {
            for (int i = 0; i < AbilitySlots.Count; i++)
            {
                if (scene.Me.Def.Ability((AbilitySlot)i)?.Guard == null) continue;
                var state = scene.Own.Ability((AbilitySlot)i);
                if (scene.CanPress((AbilitySlot)i) || state.Charges == 0 && state.NextChargeTick <= pressTick && state.NextCastTick <= pressTick) return (AbilitySlot)i;
            }
            return null;
        }
    }

    /// <summary>
    /// The Smith (SPEC section 10): be there when he comes, break his seals with blocks, claim him, and keep the others from it. At most two go, the nearest who are
    /// healthy, and everyone works that out alone from what the team sees.
    /// </summary>
    internal sealed class SmithMode : IBotMode
    {
        private const int Party = 2, JungleHeadStartMm = 8_000, NearMm = 14_000, ElsewhereMm = 24_000, FreshTicks = 6 * Simulation.TicksPerSecond;
        private const int FrontMm = 4_500, AsideMm = 6_000, OutsideMm = 10_500, ClaimMm = 2_000, DisturbMm = 4_500, BadOdds = 65, StayPercent = 35, WorthRams = 3;

        public int Desire(BotScene scene)
        {
            var smith = scene.View.Smith;
            // Two seconds of standing still. Everything else can wait.
            if (smith.ClaimOf(scene.Me.Id).HasValue) return Wants.Claim;

            int tick = scene.Tick, age = BotSmith.AgeAt(tick), visit = BotSmith.VisitAt(tick), distance = scene.DistanceTo(SmithState.Place);
            if (age < -SmithClock.WarnTicks || age >= 0 && !smith.IsHere || age >= SmithClock.StayTicks) return Wants.None;
            bool isThere = distance <= OutsideMm + 1_000;
            // Who has him in mind goes. Who has not, but sees him kneel in front of himself, takes him.
            if (!scene.Memory.WantsSmith && !(smith.IsKneeling && isThere)) return Wants.None;
            if (age < scene.Skill.SmithFromTicks && !isThere) return Wants.None;
            if (scene.HpPercent < (isThere ? StayPercent : BotSmith.ReadyPercent)) return Wants.None;

            int arrives = tick + scene.WalkTicks(SmithState.Place);
            if (BotSmith.AgeAt(tick) + scene.WalkTicks(SmithState.Place) + SmithClock.ClaimTicks >= SmithClock.StayTicks) return Wants.None;
            if (!smith.IsKneeling && BotSmith.StrikesLeft(Math.Max(arrives, tick)) < SmithState.Seals - smith.BrokenSeals) return Wants.None;
            if (!isThere && Rank(scene) >= Party) return Wants.None;
            // One hit ends the claim of a foe, so whoever is there tries it against any number.
            if (!(isThere && IsTheirs(smith, scene)) && !IsWorthTheRisk(scene)) return Wants.None;
            // Three or four rams end a match, one or two do not.
            return SmithState.RamsByVisit[visit] >= WorthRams ? Wants.BigSmith : Wants.Smith;
        }

        public BotWish Act(BotScene scene)
        {
            var smith = scene.View.Smith;
            if (smith.ClaimOf(scene.Me.Id) is SmithClaim mine)
            {
                // Without a word the rams take the shorter road. Who thinks of the map shows the one that is worth more.
                if (scene.Memory.SmithPinged == mine.StartTick || scene.Skill.SmithPercent < 50) return default;
                scene.Memory.SmithPinged = mine.StartTick;
                return BotWish.Ping(TeamPlan.Lane(scene.View));
            }

            // Somebody of theirs kneels beside him: any damage ends it.
            foreach (var foe in scene.Foes)
                if (smith.ClaimOf(foe.Id).HasValue) return Fight(scene, foe);
            if (Nearest(scene) is SeenHero rival && (scene.DistanceTo(rival.Place) <= DisturbMm || !smith.IsKneeling && scene.DistanceTo(rival.Place) <= scene.Me.Def.Basic.RangeMm))
                return Fight(scene, rival);

            if (smith.IsKneeling)
            {
                foreach (var friend in scene.View.Friends)
                    if (smith.ClaimOf(friend.Id).HasValue) return BotWish.Walk(new Vec2(FrontMm, friend.Index == 0 ? FrontMm / 2 : -FrontMm / 2)); // between him and the others
                return scene.DistanceTo(SmithState.Place) > ClaimMm + 500 ? BotWish.Walk(TowardMe(scene, ClaimMm)) : BotWish.Claim();
            }
            return BotWish.Walk(Post(scene));
        }

        /// <summary>Everybody is told who claims.</summary>
        private static bool IsTheirs(SeenSmith smith, BotScene scene)
        {
            foreach (var claim in smith.Claims ?? Array.Empty<SmithClaim>())
                if (EntityIds.IsHero(claim.HeroId) && (claim.HeroId - EntityIds.FirstHero) / 3 != (scene.Me.Id - EntityIds.FirstHero) / 3) return true;
            return false;
        }

        private static BotWish Fight(BotScene scene, in SeenHero foe) => BotKit.Against(scene, foe, true) ?? BotWish.Attack(foe.Id);

        private static Vec2 TowardMe(BotScene scene, int mm) =>
            scene.DistanceTo(SmithState.Place) <= mm || !Direction.TryFrom(scene.Me.Place - SmithState.Place, out var way) ? scene.Me.Place : SmithState.Place + way.Offset(mm);

        /// <summary>Of a foe in the pit or beside it.</summary>
        private static SeenHero? Nearest(BotScene scene)
        {
            SeenHero? best = null;
            foreach (var foe in scene.Foes)
                if (Ranges.InRange(SmithState.Place, foe.Place, SmithState.PitRadiusMm) && (!best.HasValue || scene.DistanceTo(foe.Place) < scene.DistanceTo(best.Value.Place))) best = foe;
            return best;
        }

        /// <summary>His line follows whoever is nearest. That is the one whose guard will be up, and the others stand where it does not go. With no guard they wait outside.</summary>
        private static Vec2 Post(BotScene scene)
        {
            int strike = BotSmith.NextStrike(scene.Tick) ?? scene.Tick;
            int front = -1;
            foreach (var friend in scene.View.Friends)
            {
                bool isMe = friend.Id == scene.Me.Id;
                if (!isMe && !Ranges.InRange(SmithState.Place, friend.Place, OutsideMm + 1_000)) continue;
                bool isReady = isMe ? BotSmith.GuardFor(scene, strike).HasValue : IsGuardReady(scene, friend, strike);
                if (isReady && (front < 0 || IsHeld(friend) && !IsHeld(scene.View.Friends[front]))) front = IndexOf(scene, friend.Id);
            }
            if (front < 0) return new Vec2(-OutsideMm, 0);
            if (scene.View.Friends[front].Id == scene.Me.Id) return new Vec2(-FrontMm, 0);
            return new Vec2(-AsideMm, scene.Me.Index == 0 || scene.Me.Index == 1 && scene.View.Friends[front].Index == 2 ? AsideMm : -AsideMm);
        }

        private static int IndexOf(BotScene scene, int id)
        {
            for (int i = 0; i < scene.View.Friends.Count; i++)
                if (scene.View.Friends[i].Id == id) return i;
            return -1;
        }

        private static bool IsHeld(in SeenHero hero) => hero.Def.W?.Guard?.IsHeld == true;

        private static bool IsGuardReady(BotScene scene, in SeenHero friend, int tick)
        {
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (friend.Def.Ability((AbilitySlot)i) is AbilityDef ability && ability.Guard.HasValue)
                    return scene.Memory.IsFriendReady(friend.Index, (AbilitySlot)i, ability, tick, scene.Skill.ReactionTicks);
            return false;
        }

        /// <summary>How many healthy friends are nearer to him. The one from the jungle has nothing to lose by going.</summary>
        private static int Rank(BotScene scene)
        {
            long own = Way(scene.Me);
            int rank = 0;
            foreach (var friend in scene.View.Friends)
            {
                if (friend.Id == scene.Me.Id || friend.Hp * 100L < friend.MaxHp * (long)BotSmith.ReadyPercent) continue;
                long way = Way(friend);
                if (way < own || way == own && friend.Id < scene.Me.Id) rank++;
            }
            return rank;

            static long Way(in SeenHero hero) => (hero.Place - SmithState.Place).Length - (hero.Index == 1 ? JungleHeadStartMm : 0);
        }

        /// <summary>
        /// Not into more foes than friends. Those it sees there count, those it has just seen elsewhere or knows to be dead do not, and of the others every second one.
        /// Who has no sense for it only sees who is there.
        /// </summary>
        private static bool IsWorthTheRisk(BotScene scene)
        {
            int friends = 0, there = 0, unknown = 0;
            foreach (var friend in scene.View.Friends)
                if (friend.Id == scene.Me.Id || Ranges.InRange(SmithState.Place, friend.Place, NearMm)) friends++;
            for (int foe = 0; foe < WorldState.SeatCount / 2; foe++)
            {
                if (scene.View.FoeIsDead[foe]) continue;
                int seen = scene.Memory.SeenAt(foe, out Vec2 last);
                if (scene.FindNoticed(foe) is SeenHero now && Ranges.InRange(SmithState.Place, now.Place, NearMm)) there++;
                else if (seen < 0 || scene.Tick - seen > FreshTicks || Ranges.InRange(SmithState.Place, last, ElsewhereMm)) unknown++;
            }
            if (there > 0 && scene.Odds(SmithState.Place) < BadOdds) return false;
            // The second one is on the way when the first one sets out.
            return !scene.HasSense || there * 2 + unknown <= Math.Max(friends, Math.Min(Party, scene.View.Friends.Count)) * 2;
        }
    }
}
