using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// One thought of one bot: what its team sees, itself, and what it has noticed by now. The questions that several modes ask are here.
    /// </summary>
    public sealed class BotScene
    {
        /// <summary>Everyone this near to a fight is counted in.</summary>
        public const int FightMm = 9_000;

        private const int FightTicks = 5 * Simulation.TicksPerSecond;

        private readonly List<SeenHero> _noticed = new List<SeenHero>();

        internal BotScene(TeamView view, SeenHero me, BotRole role, BotSkill skill, BotMemory memory)
        {
            View = view;
            Me = me;
            Own = view.Own[me.Index];
            Role = role;
            Skill = skill;
            Memory = memory;
            foreach (var foe in view.Foes)
            {
                if (!memory.HasNoticed(foe.Index, view.Tick, skill.ReactionTicks)) continue;
                bool isTold = !(foe.Cast is SeenCast cast) || memory.SawStart(foe.Index, cast);
                _noticed.Add(isTold ? foe : new SeenHero(foe.Id, foe.Place, foe.Hp, foe.MaxHp, foe.Level, foe.Def, null, foe.Spec, foe.SheetNow));
            }
        }

        public TeamView View { get; }
        public int Tick => View.Tick;
        public BotGround Ground => View.Ground;
        public SeenHero Me { get; }
        public OwnHero Own { get; }
        public BotRole Role { get; }

        /// <summary>Its own beacon, when it can jump there.</summary>
        public Vec2? JumpPlace => View.JumpPlaces[Me.Index];
        public BotSkill Skill { get; }
        public BotMemory Memory { get; }

        /// <summary>It thinks of the whole map now (<see cref="BotSkill.PlanPercent"/>).</summary>
        public bool HasPlan => Memory.HasPlan;

        /// <summary>It knows better in a fight now (<see cref="BotSkill.SensePercent"/>).</summary>
        public bool HasSense => Memory.HasSense;

        /// <summary>The foes it has had time to react to.</summary>
        public IReadOnlyList<SeenHero> Foes => _noticed;

        public int HpPercent => (int)(Me.Hp * 100L / Me.MaxHp);
        public bool IsRanged => Me.Def.Basic.RangeMm > 4_000;

        /// <summary>Its own road. A jungle bot has none.</summary>
        public SmithLane? OwnLane => Role == BotRole.UpperLane ? SmithLane.Upper : Role == BotRole.LowerLane ? SmithLane.Lower : (SmithLane?)null;

        public int DistanceTo(Vec2 place) => (int)(place - Me.Place).Length;

        /// <summary>About how long the walk there takes. Ways through the forest are longer than straight ones.</summary>
        public int WalkTicks(Vec2 place) => (int)(DistanceTo(place) * 120L / 100 * Simulation.TicksPerSecond / Me.SpeedMmPerSec);

        public SeenHero? NearestFoe(int withinMm)
        {
            SeenHero? best = null;
            long nearest = (long)withinMm * withinMm + 1;
            foreach (var foe in _noticed)
            {
                long distance = (foe.Place - Me.Place).LengthSquared;
                if (distance >= nearest) continue;
                best = foe;
                nearest = distance;
            }
            return best;
        }

        /// <summary>The structure of the other team that would shoot at a hero who stands here. An own minion in its reach takes the shots.</summary>
        public SeenStructure? DangerAt(Vec2 place, bool minionsHelp = true, int moreMm = 0)
        {
            foreach (var structure in View.Structures)
            {
                if (structure.IsOwn || !Ranges.InRange(structure.Place, place, structure.ReachMm + moreMm)) continue;
                if (!minionsHelp || CountMinions(true, structure.Place, structure.ReachMm) == 0) return structure;
            }
            return null;
        }

        /// <summary>
        /// The way out past a gate or core of theirs would kill it if it stayed any longer. One shot is in the air, one comes before it has turned round, and one more
        /// each second in reach, together with the blows of the foes near it. Whoever is behind a gate has to pass it. A wave takes the shots, unless a foe is near:
        /// whoever hits him draws them.
        /// </summary>
        public bool IsLastMomentToLeave()
        {
            foreach (var structure in View.Structures)
            {
                int distance = DistanceTo(structure.Place), reach = structure.ReachMm;
                if (structure.IsOwn) continue;
                bool isBehind = structure.Kind == UnitKind.Gate && Me.Place.X > structure.Place.X;
                if (distance > (isBehind ? 2 * reach : reach)) continue;
                if (CountMinions(true, structure.Place, reach) >= 2 && !NearestFoe(FightMm).HasValue) continue;
                var numbers = LaneNumbers.Of(structure.Kind);
                int way = (isBehind ? reach + Math.Min(distance, reach) : reach - distance) * Simulation.TicksPerSecond / Me.SpeedMmPerSec;
                var own = new BotDefence(Me);
                long damage = own.Left(UnitGrowth.DamageToHero(structure.Kind, numbers.Damage, Tick), HitKind.Physical) * (2 + way / numbers.PeriodTicks);
                foreach (var foe in _noticed)
                    if (Ranges.InRange(foe.Place, Me.Place, FightMm)) damage += BotKit.DamageIn(foe, own, way + Skill.ThinkTicks, _ => false);
                if (Me.Hp <= damage) return true;
            }
            return false;
        }

        public int CountMinions(bool own, Vec2 place, int rangeMm)
        {
            int count = 0;
            foreach (var minion in View.Minions)
                if (minion.IsOwn == own && Ranges.InRange(place, minion.Place, rangeMm)) count++;
            return count;
        }

        /// <summary>
        /// How a fight here would go, in percent: 100 is even, 200 is twice as good for us. Each side's damage of the next seconds against
        /// the HP of the other one, with what the bot remembers of cooldowns. Minions and gates count where they reach.
        /// </summary>
        public int Odds(Vec2 place)
        {
            long ourDamage = 0, ourHp = 0, theirDamage = 0, theirHp = 0;
            List<SeenHero> us = new List<SeenHero>(), them = new List<SeenHero>();
            foreach (var friend in View.Friends) if (friend.Id == Me.Id || Ranges.InRange(place, friend.Place, FightMm)) us.Add(friend);
            for (int foe = 0; foe < WorldState.SeatCount / 2; foe++) if (FindNoticed(foe) is SeenHero seen && Ranges.InRange(place, seen.Place, FightMm)) them.Add(seen);
            BotDefence ours = BotDefence.Of(us), theirs = BotDefence.Of(them);
            foreach (var friend in us)
            {
                ourHp += friend.Hp;
                ourDamage += BotKit.DamageIn(friend, theirs, FightTicks, slot => friend.Id == Me.Id
                    ? IsCharged(slot) : Memory.IsFriendReady(friend, slot, friend.Def.Ability(slot)!, Tick, Skill.ReactionTicks));
            }
            foreach (var foe in them)
            {
                theirHp += foe.Hp;
                theirDamage += BotKit.DamageIn(foe, ours, FightTicks, slot => Memory.IsReady(foe.Index, foe, slot, foe.Def.Ability(slot)!, Tick, Skill.ReactionTicks));
            }
            if (theirHp == 0) return 1_000;
            foreach (var minion in View.Minions)
            {
                if (!Ranges.InRange(place, minion.Place, LaneNumbers.HelpMm)) continue;
                var numbers = LaneNumbers.Of(minion.Kind);
                long damage = (minion.IsOwn ? theirs : ours).Left(UnitGrowth.DamageToHero(minion.Kind, numbers.Damage, Tick), HitKind.Physical) * FightTicks / numbers.PeriodTicks / 2; // not all of them turn round
                if (minion.IsOwn) ourDamage += damage;
                else theirDamage += damage;
            }
            foreach (var structure in View.Structures)
            {
                if (!Ranges.InRange(place, structure.Place, structure.ReachMm)) continue;
                long damage = (structure.IsOwn ? theirs : ours).Left(UnitGrowth.DamageToHero(structure.Kind, LaneNumbers.Of(structure.Kind).Damage, Tick), HitKind.Physical) * FightTicks / Simulation.TicksPerSecond;
                // With a wave in reach it mostly shoots at that.
                if (CountMinions(!structure.IsOwn, structure.Place, structure.ReachMm) >= 2) damage /= 3;
                if (structure.IsOwn) ourDamage += damage;
                else theirDamage += damage;
            }
            long odds = 100 * ourDamage * ourHp / Math.Max(1, theirDamage * theirHp);
            return (int)Math.Min(1_000, odds * (100 + Memory.MisjudgePercent + Skill.BravePercent) / 100);
        }

        /// <summary>It has it for the fight to come. A leap needs a mark first, but whoever fights gets one, and of everybody else it reckons the same way.</summary>
        private bool IsCharged(AbilitySlot slot)
        {
            var state = Own.Ability(slot);
            return Me.Def.Ability(slot) is AbilityDef ability && state.Charges > 0 && Tick >= state.NextCastTick && Memory.HasNoticedReady(slot, Tick) && !(Own.IsRooted && ability.Dash.HasValue);
        }

        public bool CanPress(AbilitySlot slot)
        {
            return IsCharged(slot) && Me.Def.Ability(slot) is AbilityDef ability
                && !(ability.Leap.HasValue && !CanLeap(ability.Dash!.Value)) && !(ability.Echo.HasValue && !Own.Trail.HasValue);
        }

        private bool CanLeap(DashDef dash)
        {
            foreach (var foe in View.Foes)
                if (foe.Id == Own.MarkedId) return Ranges.InRange(Me.Place, foe.Place, dash.DistanceMm);
            return false;
        }

        internal SeenHero? FindNoticed(int foe)
        {
            foreach (var seen in _noticed)
                if (seen.Index == foe) return seen;
            return null;
        }
    }
}
