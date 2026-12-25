using System;

namespace Relay.Sim
{
    /// <summary>
    /// One thing a bot can be busy with. All of them say how much they want it, and the one that wants it most acts alone. The idea is
    /// from Dota's bots, whose modes bid with a desire. A hero that needs something of its own gets one more mode in the list.
    /// </summary>
    public interface IBotMode
    {
        /// <summary>From 0, not at all, to 100, nothing else matters. Of equal ones the first in the list wins.</summary>
        int Desire(BotScene scene);

        /// <summary>Only asked after it has won. What the hero should do now.</summary>
        BotWish Act(BotScene scene);
    }

    /// <summary>What a mode wants, in one place, so that they can be weighed against each other.</summary>
    internal static class Wants
    {
        public const int None = 0, Idle = 10, Lane = 40, Group = 46, Smith = 65, BigSmith = 94, Claim = 97, Camp = 50, Help = 56, Defend = 60, Press = 63, Siege = 64, Fight = 66, Careful = 70, Ring = 74,
            SaveCore = 78, Kill = 84, Break = 86, GoHome = 92, Assault = 94, EndIt = 95;
    }

    /// <summary>
    /// What the three do together. Each bot works it out from what the team sees, so all three come to the same answer without talking.
    /// </summary>
    internal static class TeamPlan
    {
        /// <summary>From here on they move together even if every gate stands.</summary>
        public const int GroupTick = 8 * 60 * Simulation.TicksPerSecond;

        /// <summary>From here on it matters who would win at 15:00.</summary>
        public const int LateTick = 13 * 60 * Simulation.TicksPerSecond;

        /// <summary>From here on a tie leads to the ring.</summary>
        public const int RingTick = MatchClock.OvertimeTick - 15 * Simulation.TicksPerSecond;

        public static bool IsGrouping(TeamView view) => view.Tick >= GroupTick || Count(view, own: true) < 2 || Count(view, own: false) < 2;

        /// <summary>Where a gate of theirs is down, otherwise the weaker one. Of equal ones where the own wave is further.</summary>
        public static SmithLane Lane(TeamView view)
        {
            int upper = GateHp(view, SmithLane.Upper), lower = GateHp(view, SmithLane.Lower);
            if (upper == lower) return Lanes.OwnFront(view, SmithLane.Upper) >= Lanes.OwnFront(view, SmithLane.Lower) ? SmithLane.Upper : SmithLane.Lower;
            return upper < lower ? SmithLane.Upper : SmithLane.Lower;
        }

        /// <summary>Above zero when the own team would win at 15:00, 0 when it would be a tie.</summary>
        public static int Lead(TeamView view)
        {
            int core = 0, gates = 0;
            foreach (var structure in view.Structures)
            {
                int hp = structure.IsOwn ? structure.Hp : -structure.Hp;
                if (structure.Kind == UnitKind.Core) core += hp;
                else gates += hp;
            }
            return core != 0 ? core : gates;
        }

        /// <summary>How many more of the own team are alive. The scoreboard shows it.</summary>
        public static int AliveLead(TeamView view)
        {
            int lead = 0;
            foreach (var hero in view.Own)
                if (hero.IsAlive) lead++;
            foreach (bool isDead in view.FoeIsDead)
                if (!isDead) lead--;
            return lead;
        }

        public static int Count(TeamView view, bool own)
        {
            int gates = 0;
            foreach (var structure in view.Structures)
                if (structure.IsOwn == own && structure.Kind == UnitKind.Gate) gates++;
            return gates;
        }

        private static int GateHp(TeamView view, SmithLane lane)
        {
            foreach (var structure in view.Structures)
                if (!structure.IsOwn && structure.Lane == lane) return structure.Hp;
            return 0;
        }
    }

    /// <summary>
    /// Goes home when it is low, and stays until it is full. It recalls when that is quicker than the walk and nobody is near who would stop it.
    /// </summary>
    internal sealed class RetreatMode : IBotMode
    {
        private const int CalmPercent = 35, FullPercent = 95, DashMm = 6_000;
        // It is only worth it when it wins some seconds, and a failed try is followed by some seconds of walking away.
        private const int RecallGainTicks = 2 * Simulation.TicksPerSecond, RestTicks = 3 * Simulation.TicksPerSecond;
        private const int AloneMm = 14_000, CalmMm = 8_000, LostTicks = 4 * Simulation.TicksPerSecond;

        public int Desire(BotScene scene)
        {
            var memory = scene.Memory;
            if (scene.HpPercent >= FullPercent) memory.IsGoingHome = false;
            else if (scene.HpPercent < scene.Skill.HomePercent) memory.IsGoingHome = true;
            else if (scene.HasSense && scene.IsLastMomentToLeave()) memory.IsGoingHome = true;
            // Who plans ahead does not wait for the last moment, but goes when nothing is lost by it.
            else if (scene.HasPlan && scene.HpPercent < CalmPercent && !scene.NearestFoe(BotScene.FightMm).HasValue && memory.CampId == EntityIds.None)
                memory.IsGoingHome = true;
            // In the last seconds of overtime there is no time to go home.
            if (scene.Tick >= MatchClock.OvertimeTick && scene.View.RingIsOurs == false) memory.IsGoingHome = false;
            memory.IsGoingShopping = WantsToShop(scene);
            return memory.IsGoingHome || memory.IsGoingShopping ? Wants.GoHome : Wants.None;
        }

        /// <summary>When nobody is there whom he would leave alone with his lane, and he is not at a camp. A foe who turns up ends it.</summary>
        private static bool WantsToShop(BotScene scene) => scene.Own.IsTripWorthIt && scene.Skill != BotSkill.Beginner && scene.Tick < MatchClock.OvertimeTick
            && scene.Memory.CampId == EntityIds.None && !scene.NearestFoe(BotScene.FightMm).HasValue
            && (scene.Memory.IsGoingShopping || scene.CountMinions(false, scene.Me.Place, CalmMm) == 0);

        public BotWish Act(BotScene scene)
        {
            Vec2 home = scene.Ground.Fountain;
            if (scene.NearestFoe(DashMm).HasValue && scene.DistanceTo(home) > DashMm && BotKit.GetAway(scene, home) is BotWish dash) return dash;
            if (!IsWorthRecalling(scene, home)) return BotWish.Walk(home);
            scene.Memory.NextRecallTick = scene.Tick + RecallStage.ChannelTicks + RestTicks;
            return BotWish.Recall();
        }

        private static bool IsWorthRecalling(BotScene scene, Vec2 home)
        {
            if (scene.Tick < scene.Memory.NextRecallTick || scene.Own.IsBusy || scene.Own.IsRooted || scene.Own.IsWindingUp) return false;
            if (scene.WalkTicks(home) < RecallStage.ChannelTicks + RecallGainTicks) return false;
            for (int foe = 0; foe < WorldState.SeatCount / 2; foe++)
            {
                // Also one who has just gone out of sight.
                int seen = scene.Memory.SeenAt(foe, out Vec2 last);
                if (seen >= 0 && scene.Tick - seen <= LostTicks && scene.DistanceTo(last) <= AloneMm) return false;
            }
            if (scene.CountMinions(false, scene.Me.Place, CalmMm) > 0 || scene.DangerAt(scene.Me.Place, minionsHelp: false, moreMm: 1_000).HasValue) return false;
            foreach (var camp in scene.View.Camps)
                if (camp.Hp > 0 && scene.DistanceTo(camp.Place) <= CalmMm) return false;
            return true;
        }
    }

    /// <summary>Fights a foe when that looks good, and keeps away when it looks bad.</summary>
    internal sealed class FightMode : IBotMode
    {
        private const int SeekMm = 8_500, BusyMm = 4_000, CloseMm = 2_800, KillTicks = 3 * Simulation.TicksPerSecond;
        private const int GoodOdds = 118, StayOdds = 85, BadOdds = 65;

        private bool _isBackingOff;

        public int Desire(BotScene scene)
        {
            _isBackingOff = false;
            if (!(Prey(scene, out bool canKill) is SeenHero foe))
            {
                scene.Memory.FoeSince = -1;
                return Wants.None;
            }
            int distance = scene.DistanceTo(foe.Place), odds = scene.Odds(foe.Place);
            if (!scene.Memory.HasDecided(scene.Tick, distance <= foe.Def.Basic.RangeMm + 500, scene.Skill.HesitateTicks)) return Wants.None;
            if (canKill && odds >= BadOdds) return Wants.Kill;
            if (odds >= GoodOdds || distance <= BusyMm && odds >= StayOdds) return Wants.Fight;
            if (odds >= BadOdds || distance > BotScene.FightMm) return Wants.None;
            _isBackingOff = true;
            return Wants.Careful;
        }

        public BotWish Act(BotScene scene)
        {
            var foe = Prey(scene, out bool canKill)!.Value;
            if (_isBackingOff)
            {
                if (scene.DistanceTo(foe.Place) < BusyMm && scene.HpPercent < 60 && BotKit.GetAway(scene, scene.Ground.Fountain) is BotWish dash) return dash;
                return BotWish.Walk(Lanes.Shelter(scene));
            }
            if (BotKit.IsBehindArms(scene, foe)) return BotKit.AroundArms(scene, foe);
            if (BotKit.Against(scene, foe, canKill || scene.Odds(foe.Place) >= GoodOdds) is BotWish cast) return cast;
            // An archer steps back between two arrows when someone comes near.
            int reach = scene.Me.Def.Basic.RangeMm, distance = scene.DistanceTo(foe.Place);
            if (scene.IsRanged && distance < reach / 2 && scene.Own.AttackReadyTick > scene.Tick + 6 && Direction.TryFrom(scene.Me.Place - foe.Place, out var away))
            {
                Vec2 back = scene.Me.Place + away.Offset(2_000);
                return (distance < CloseMm ? BotKit.GetAway(scene, back, isStraight: true) : null) ?? BotWish.Walk(back);
            }
            return BotWish.Attack(foe.Id);
        }

        /// <summary>The one that dies first, among those near enough.</summary>
        private static SeenHero? Prey(BotScene scene, out bool canKill)
        {
            SeenHero? best = null;
            long lowest = long.MaxValue;
            canKill = false;
            foreach (var foe in scene.Foes)
            {
                int distance = scene.DistanceTo(foe.Place);
                if (distance > SeekMm || IsGone(scene, foe, distance)) continue;
                bool isKill = foe.Hp <= BotKit.DamageIn(scene.Me, new BotDefence(foe), KillTicks, scene.CanPress) && !scene.DangerAt(foe.Place, minionsHelp: false).HasValue;
                // He stands under his gate, and nobody else is there to take its shots.
                if (!isKill && scene.HasSense && scene.DangerAt(foe.Place).HasValue) continue;
                long score = (long)foe.Hp + distance / 10;
                if (score >= lowest) continue;
                lowest = score;
                best = foe;
                canKill = isKill;
            }
            return best;
        }

        /// <summary>He runs, he is out of reach, and there is nothing left to catch him with. Following him across the map is for beginners.</summary>
        private static bool IsGone(BotScene scene, in SeenHero foe, int distance)
        {
            if (!scene.HasSense || distance <= scene.Me.Def.Basic.RangeMm + 1_200) return false;
            Vec2 later = scene.Memory.Ahead(foe.Index, Simulation.TicksPerSecond);
            if (scene.DistanceTo(later) < distance + scene.Me.Def.SpeedMmPerSec / 2) return false;
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (scene.CanPress((AbilitySlot)i) && scene.Me.Def.Ability((AbilitySlot)i) is AbilityDef ability && (ability.Dash.HasValue || ability.Shot.HasValue)) return false;
            return true;
        }
    }

    /// <summary>The own road: last hits, the wave, and the gate behind it.</summary>
    internal sealed class LaneMode : IBotMode
    {
        public int Desire(BotScene scene) => scene.OwnLane.HasValue ? Wants.Lane : Wants.Idle;

        // A jungle bot with nothing else to do walks with the wave the team wants to push.
        public BotWish Act(BotScene scene) => Lanes.Play(scene, scene.OwnLane ?? TeamPlan.Lane(scene.View));
    }

    /// <summary>
    /// Moves with others: a jungle bot joins the better wave when someone of theirs is dead, and later in the match, and when a gate of
    /// theirs is down all go through that hole together. Until then two waves that push are worth more than one.
    /// </summary>
    internal sealed class GroupMode : IBotMode
    {
        private const int AheadMm = 5_000;

        public int Desire(BotScene scene)
        {
            if (!scene.HasPlan) return Wants.None;
            // Someone of theirs is dead: now is the time for a gate.
            if (scene.Role == BotRole.Jungle && scene.HpPercent >= 45 && TeamPlan.AliveLead(scene.View) > 0) return Wants.Press;
            if (!TeamPlan.IsGrouping(scene.View)) return Wants.None;
            var lane = TeamPlan.Lane(scene.View);
            if (!scene.OwnLane.HasValue || scene.OwnLane == lane) return Wants.Group;
            if (TeamPlan.Count(scene.View, own: false) == 2 && scene.Tick < TeamPlan.LateTick) return Wants.None;
            // It takes its own wave to where it pushes by itself before it leaves.
            return Lanes.OwnFront(scene.View, scene.OwnLane.Value) >= Lanes.HalfWay(scene.Ground, scene.OwnLane.Value) + AheadMm ? Wants.Group : Wants.None;
        }

        public BotWish Act(BotScene scene) => Lanes.Play(scene, TeamPlan.Lane(scene.View));
    }

    /// <summary>
    /// A gate or core in front of it that can fall soon. Then the foes around do not matter any more, and for a core not even the own life.
    /// </summary>
    internal sealed class SiegeMode : IBotMode
    {
        private const int LookMm = 14_000, BreakTicks = 7 * Simulation.TicksPerSecond, EndTicks = 11 * Simulation.TicksPerSecond;

        private int _targetId;

        public int Desire(BotScene scene)
        {
            _targetId = EntityIds.None;
            if (!scene.HasPlan || scene.HpPercent < 25) return Wants.None;
            bool isCoreOpen = TeamPlan.Count(scene.View, own: false) < 2;
            foreach (var structure in scene.View.Structures)
            {
                if (structure.IsOwn || scene.DistanceTo(structure.Place) > LookMm || structure.Kind == UnitKind.Core && !isCoreOpen) continue;
                if (scene.CountMinions(true, structure.Place, structure.ReachMm) == 0) continue;
                _targetId = structure.Id;
                int ticks = TicksToFall(scene, structure, out int friends), foes = 0;
                foreach (var foe in scene.Foes)
                    if (Ranges.InRange(structure.Place, foe.Place, LookMm)) foes++;
                if (structure.Kind == UnitKind.Core && ticks <= EndTicks) return Wants.EndIt;
                if (ticks <= BreakTicks) return Wants.Break;
                return friends >= foes && scene.HpPercent >= 50 ? Wants.Siege : Wants.None;
            }
            return Wants.None;
        }

        public BotWish Act(BotScene scene) => BotWish.Attack(_targetId);

        private static int TicksToFall(BotScene scene, SeenStructure structure, out int friends)
        {
            int perSecond = 0;
            friends = 0;
            foreach (var friend in scene.View.Friends)
            {
                if (!Ranges.InRange(structure.Place, friend.Place, LookMm) || friend.Hp * 100L < friend.MaxHp * 25L) continue;
                friends++;
                perSecond += friend.BasicDamage * 100 / (100 + UnitGrowth.GateArmor(scene.Tick)) * Simulation.TicksPerSecond / friend.Def.Basic.PeriodTicks;
            }
            foreach (var minion in scene.View.Minions)
            {
                var numbers = LaneNumbers.Of(minion.Kind);
                if (minion.IsOwn && Ranges.InRange(structure.Place, minion.Place, numbers.ReachMm + LaneNumbers.Of(structure.Kind).RadiusMm))
                    perSecond += numbers.Damage * numbers.StructureFactor * Simulation.TicksPerSecond / numbers.PeriodTicks;
            }
            return perSecond == 0 ? int.MaxValue : (int)((long)structure.Hp * Simulation.TicksPerSecond / perSecond);
        }
    }

    /// <summary>
    /// Ends the match: goes in with the wave and hits the gate or core as soon as one own minion is in its reach, whatever the foes do.
    /// A push that turns round before the gate is worth nothing. It begins in three cases: a wave is about to arrive where the bot is, more
    /// of the own team are alive, or it is late and the own team would not win at 15:00. Whoever would win may wait. Against bots that never
    /// go in together late these win 68 of 100, against bots that always do 42 (22 December, 200 matches each, regular strength).
    /// </summary>
    internal sealed class AssaultMode : IBotMode
    {
        /// <summary>A won fight or a good wave counts from here on.</summary>
        public const int ChanceTick = 2 * 60 * Simulation.TicksPerSecond;

        /// <summary>From here on whoever is behind, or even, goes in with everybody.</summary>
        public const int LateTick = 9 * 60 * Simulation.TicksPerSecond;

        private const int LookMm = 14_000, ThereMm = 18_000, NearMm = 25_000, CloseMm = 3_500, WaveMm = 7_000;
        private const int WaveSize = 3, ChanceHpPercent = 45;

        public int Desire(BotScene scene)
        {
            if (!scene.HasPlan || scene.Memory.IsGoingHome || scene.HpPercent < BotState.RetreatPercent) return Wants.None;
            if (scene.Tick < ChanceTick || scene.Tick >= TeamPlan.RingTick) return Wants.None;
            int lead = TeamPlan.AliveLead(scene.View);
            if (lead < 0 || IsNeededAtHome(scene)) return Wants.None;

            foreach (var structure in scene.View.Structures)
                if (IsTarget(scene, structure) && scene.DistanceTo(structure.Place) < ThereMm
                    && scene.CountMinions(true, structure.Place, structure.ReachMm + 4_000) >= WaveSize) return Wants.Assault;
            if (scene.Tick >= LateTick && TeamPlan.Lead(scene.View) <= 0) return Wants.Assault;

            if (lead == 0 || scene.HpPercent < ChanceHpPercent) return Wants.None;
            var lane = Goal(scene);
            int front = Lanes.OwnFront(scene.View, lane);
            return front > Lanes.HalfWay(scene.Ground, lane) + 10_000 && scene.DistanceTo(scene.Ground.PointAt(lane, front)) < NearMm ? Wants.Assault : Wants.None;
        }

        public BotWish Act(BotScene scene)
        {
            var lane = Goal(scene);
            foreach (var structure in scene.View.Structures)
                if (IsTarget(scene, structure) && (structure.Lane ?? lane) == lane && scene.DistanceTo(structure.Place) < LookMm
                    && scene.CountMinions(true, structure.Place, structure.ReachMm) > 0) return BotWish.Attack(structure.Id);
            // Not under his gate before the wave is there.
            if (scene.NearestFoe(CloseMm) is SeenHero foe && !(scene.HasSense && scene.DangerAt(foe.Place).HasValue)) return BotKit.Against(scene, foe, true) ?? BotWish.Attack(foe.Id);
            if (Lanes.NearestMinion(scene, WaveMm) is SeenMinion minion) return Lanes.Strike(scene, minion, 1) ?? BotWish.Attack(minion.Id);
            return Lanes.Play(scene, lane);
        }

        /// <summary>One of theirs that can be hurt.</summary>
        private static bool IsTarget(BotScene scene, SeenStructure structure) =>
            !structure.IsOwn && (structure.Kind != UnitKind.Core || TeamPlan.Count(scene.View, own: false) < 2);

        /// <summary>The road it is at the end of, otherwise the one of the team.</summary>
        private static SmithLane Goal(BotScene scene)
        {
            foreach (var structure in scene.View.Structures)
                if (!structure.IsOwn && structure.Lane is SmithLane lane && scene.DistanceTo(structure.Place) < ThereMm) return lane;
            return TeamPlan.Lane(scene.View);
        }

        /// <summary>Someone is at the open own core, and this one is nearer to it than to theirs.</summary>
        private static bool IsNeededAtHome(BotScene scene)
        {
            if (TeamPlan.Count(scene.View, own: true) == 2) return false;
            Vec2 goal = scene.Ground.FoeCore;
            foreach (var structure in scene.View.Structures)
                if (!structure.IsOwn && structure.Lane == Goal(scene)) goal = structure.Place;
            if (scene.DistanceTo(scene.Ground.Core) >= scene.DistanceTo(goal)) return false;
            foreach (var foe in scene.Foes)
                if (Ranges.InRange(foe.Place, scene.Ground.Core, LookMm)) return true;
            return false;
        }
    }

    /// <summary>Goes where an own gate or core is attacked.</summary>
    internal sealed class DefendMode : IBotMode
    {
        private const int FarMm = 45_000;

        public int Desire(BotScene scene)
        {
            if (!scene.HasPlan) return Wants.None;
            if (!(Threatened(scene) is SeenStructure structure)) return Wants.None;
            if (structure.Kind == UnitKind.Core) return Wants.SaveCore;
            // One of them is enough against a wave alone. His own mode for his road does that.
            if (scene.OwnLane.HasValue && scene.OwnLane != structure.Lane) return Wants.None;
            return scene.DistanceTo(structure.Place) <= FarMm && scene.Foes.Count > 0 ? Wants.Defend : Wants.None;
        }

        public BotWish Act(BotScene scene)
        {
            var structure = Threatened(scene)!.Value;
            // Where the gate helps to clear the wave.
            if (Lanes.NearestMinion(scene, FarMm, structure.Place, structure.ReachMm + 2_000) is SeenMinion minion && scene.DistanceTo(structure.Place) < 16_000)
                return Lanes.Strike(scene, minion, 2) ?? BotWish.Attack(minion.Id);
            // Between the structure and the own core.
            Direction.TryFrom(scene.Ground.Fountain - structure.Place, out var back);
            return BotWish.Walk(structure.Place + back.Offset(LaneNumbers.Of(structure.Kind).RadiusMm + 1_500));
        }

        /// <summary>A core that can be hurt first, then the nearest gate. "Threatened" is ruling R30, with foes instead of one lonely minion.</summary>
        private static SeenStructure? Threatened(BotScene scene)
        {
            SeenStructure? best = null;
            foreach (var structure in scene.View.Structures)
            {
                if (!structure.IsOwn) break;
                if (structure.Kind == UnitKind.Core && TeamPlan.Count(scene.View, own: true) == 2) continue;
                int weight = scene.CountMinions(false, structure.Place, JungleBot.ThreatMm);
                foreach (var foe in scene.Foes)
                    if (Ranges.InRange(structure.Place, foe.Place, JungleBot.ThreatMm)) weight += 3;
                if (weight < 3) continue;
                if (structure.Kind == UnitKind.Core) return structure;
                if (!best.HasValue || scene.DistanceTo(structure.Place) < scene.DistanceTo(best.Value.Place)) best = structure;
            }
            return best;
        }
    }

    /// <summary>The camps: always the one that can be hit first.</summary>
    internal sealed class JungleMode : IBotMode
    {
        private const int LongestWaitTicks = 12 * Simulation.TicksPerSecond, InvadeTicks = 8 * Simulation.TicksPerSecond, ArrivedMm = 1_500;

        public int Desire(BotScene scene)
        {
            var memory = scene.Memory;
            if (scene.Role != BotRole.Jungle || !(Choose(scene) is SeenCamp camp))
            {
                memory.CampId = EntityIds.None;
                return Wants.None;
            }
            memory.CampId = camp.Id;
            // Later a wave that is already far forward comes first, unless the fight with the camp has begun.
            if (scene.HasPlan && TeamPlan.IsGrouping(scene.View) && scene.DistanceTo(camp.Place) > CampNumbers.LeashMm)
            {
                var lane = TeamPlan.Lane(scene.View);
                if (Lanes.OwnFront(scene.View, lane) > Lanes.HalfWay(scene.Ground, lane) + 10_000) return Wants.Lane;
            }
            return Wants.Camp;
        }

        public BotWish Act(BotScene scene)
        {
            var camp = Find(scene)!.Value;
            // An archer has to come nearer than her bow reaches, or the camp has nobody to fight, gives up and heals.
            if (camp.Hp == 0 || scene.DistanceTo(camp.Home) > CampNumbers.LeashMm - 500) return BotWish.Walk(camp.Home);
            return BotKit.AgainstUnits(scene, camp.Place, (place, range) => 1, 1) ?? BotWish.Attack(camp.Id);
        }

        private static SeenCamp? Find(BotScene scene)
        {
            foreach (var camp in scene.View.Camps)
                if (camp.Id == scene.Memory.CampId) return camp;
            return null;
        }

        private static SeenCamp? Choose(BotScene scene)
        {
            // One that is hurt gets finished.
            if (Find(scene) is SeenCamp current && current.Hp > 0 && scene.DistanceTo(current.Place) < CampNumbers.LeashMm) return current;

            SeenCamp? best = null;
            int soonest = LongestWaitTicks;
            foreach (var camp in scene.View.Camps)
            {
                if (camp.Timer.Kind == CampTimerKind.Over) continue;
                int walk = scene.WalkTicks(camp.Home), cost = walk;
                if (camp.Timer.Kind == CampTimerKind.Returns) cost = Math.Max(walk, camp.Timer.ReturnTick - scene.Tick);
                if (camp.Timer.Kind == CampTimerKind.Unknown) cost += InvadeTicks / 2;
                // It stands where the camp should be, and there is none.
                if (camp.Hp == 0 && camp.Timer.Kind != CampTimerKind.Returns && scene.DistanceTo(camp.Home) < ArrivedMm) continue;
                if (!camp.IsOwnHalf)
                {
                    if (!scene.HasPlan || scene.HpPercent < 60 || !IsSafe(scene, camp.Home)) continue;
                    cost += InvadeTicks;
                }
                // The first round starts north or south, so that not every match begins the same.
                if (scene.Tick < CampNumbers.FirstSpawnTick && camp.Home.Y != 0 && camp.Home.Y > 0 != scene.Memory.StartsNorth) continue;
                if (cost >= soonest) continue;
                soonest = cost;
                best = camp;
            }
            return best;
        }

        private static bool IsSafe(BotScene scene, Vec2 place)
        {
            for (int foe = 0; foe < WorldState.SeatCount / 2; foe++)
            {
                int seen = scene.Memory.SeenAt(foe, out Vec2 last);
                if (seen >= 0 && scene.Tick - seen < 10 * Simulation.TicksPerSecond && Ranges.InRange(last, place, 20_000)) return false;
            }
            return true;
        }
    }

    /// <summary>A trip of a jungle bot to a foe who is too far forward or already hurt, together with whoever is on that road.</summary>
    internal sealed class HelpMode : IBotMode
    {
        private const int FarMm = 32_000, RestTicks = 20 * Simulation.TicksPerSecond;

        public int Desire(BotScene scene)
        {
            var memory = scene.Memory;
            if (scene.Role != BotRole.Jungle || !scene.HasPlan || scene.HpPercent < 55 || scene.Tick < memory.NextHelpTick) return Wants.None;
            if (!Prey(scene).HasValue) return Wants.None;
            if (memory.HelpUntil <= scene.Tick)
            {
                if (memory.HelpUntil > 0)
                {
                    memory.HelpUntil = 0;
                    memory.NextHelpTick = scene.Tick + RestTicks;
                    return Wants.None;
                }
                memory.HelpUntil = scene.Tick + JungleBot.HelpTicks;
            }
            return Wants.Help;
        }

        public BotWish Act(BotScene scene) => BotWish.Walk(Prey(scene)!.Value.Place);

        private static SeenHero? Prey(BotScene scene)
        {
            SeenHero? best = null;
            int bestScore = -1;
            foreach (var foe in scene.Foes)
            {
                int distance = scene.DistanceTo(foe.Place);
                if (distance > FarMm || distance < BotScene.FightMm || scene.DangerAt(foe.Place, minionsHelp: false, moreMm: 3_000).HasValue) continue;
                bool hasFriend = false;
                foreach (var friend in scene.View.Friends)
                    hasFriend |= friend.Id != scene.Me.Id && friend.Hp * 100L > friend.MaxHp * 35L && Ranges.InRange(friend.Place, foe.Place, 14_000);
                int score = (int)(100 - foe.Hp * 100L / foe.MaxHp) + (foe.Place.X < 4_000 ? 40 : 0) - distance / 1_000;
                if (!hasFriend || score <= bestScore) continue;
                best = foe;
                bestScore = score;
            }
            return best;
        }
    }

    /// <summary>The ring of overtime, and being there when it opens.</summary>
    internal sealed class RingMode : IBotMode
    {
        private const int InsideMm = EndingStage.RingRadiusMm - 1_500;

        public int Desire(BotScene scene) =>
            scene.Tick >= TeamPlan.RingTick && TeamPlan.Lead(scene.View) == 0 ? Wants.Ring : Wants.None;

        public BotWish Act(BotScene scene)
        {
            SeenHero? inside = null;
            foreach (var foe in scene.Foes)
                if (Ranges.InRange(default, foe.Place, BotScene.FightMm) && (!inside.HasValue || foe.Hp < inside.Value.Hp)) inside = foe;
            if (inside is SeenHero rival) return BotKit.Against(scene, rival, true) ?? BotWish.Attack(rival.Id);
            return scene.DistanceTo(default) > InsideMm ? BotWish.Walk(default) : default;
        }
    }
}
