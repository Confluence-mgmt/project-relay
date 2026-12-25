using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Basic attacks up to their release, and what every hit does. When each part runs and what it may change is in Stages.cs.
    /// The rules for shields, statuses and pushes are in <see cref="HeroEffects"/>.
    /// The shot of a ranged basic then flies in <see cref="ProjectileStage"/>.
    /// </summary>
    public class CombatStage : ICombatStage
    {
        /// <summary>
        /// How far past its reach a blow still lands at its release (SPEC section 11): every blow of a minion, and that of a hero on a
        /// minion or a camp. A gate does not walk.
        /// </summary>
        public const int ReleaseGraceMm = 250;

        /// <summary>
        /// The same for a hero's blow on a hero. He steps after him (<see cref="StepAfter"/>), so this only has to cover what the step cannot: it begins one tick
        /// later than the victim's walk, and the victim may be a little faster. The most is 333 mm, a Jinwoo who walks away from a Braum. So nobody just walks
        /// out of a blow. With a dash, a run with a bonus or a slow on the attacker he does. See docs/design/MATRIX.md.
        /// </summary>
        public const int HeroReleaseGraceMm = 350;

        /// <summary>Another one only to test.</summary>
        protected virtual int GateArmorPerMinute => StatTable.GateArmorPerMinute;

        /// <summary>Whose crits he has: his own. Another one only to test, to play a match again with the sides swapped.</summary>
        protected virtual int DiceOf(HeroState hero) => hero.EntityId;

        public void UpdateAttacks(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || HasNewOrder(tick, hero.Seat))
                {
                    hero.LostTargetId = EntityIds.None;
                    hero.TargetSeenAt = hero.Position; // until he is seen, which is now, unless he has just returned to life elsewhere
                }
                if (!hero.IsAlive) continue;

                // Also for a hero that cannot act now, so that it never knows more than its team.
                bool hasTarget = Watch(world, tick, hero, out UnitInfo target);
                // Who may walk during a cast may also follow a target (ruling R33).
                if (IsHeld(hero))
                {
                    CancelWindup(world, tick, hero);
                    continue;
                }

                // A windup on someone who got out of sight goes on (ruling R34). One that his death cut short would tell of it.
                if (hero.Windup is AttackWindup windup && windup.TargetId != (hasTarget ? target.Id : hero.LostTargetId)) CancelWindup(world, tick, hero);
                if (hasTarget) Pursue(world, tick, hero, target);
            }
        }

        public void ReleaseAttacks(WorldState world, TickData tick)
        {
            // Everyone has moved, and nobody was hit yet. Who gets out of sight and dies on the same tick is lost first.
            foreach (var hero in world.Heroes)
                if (hero.IsAlive) Watch(world, tick, hero, out _);

            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || !(hero.Windup is AttackWindup windup)) continue;

                var basic = hero.Def.Basic;
                int rangeMm = hero.BasicRangeMm(world.Tick);
                if (world.Tick < windup.ReleaseTick) continue;

                // Hit or miss, the attack is spent, and so is what it had on top.
                hero.Windup = null;
                hero.NextBasic = null;
                // As fast as he is now. Who struck the moment he could keeps the hundredths of a tick, or a little attack speed would buy nothing.
                var (pace, ticks) = hero.Pace.Attack(hero.BasicHundredths, isUnbroken: windup.StartTick == hero.AttackReadyTick);
                hero.Pace = pace;
                hero.AttackReadyTick = windup.StartTick + ticks;
                int critBp = CritOf(world, hero, windup.TargetId);

                // Only a blow checks its reach again (SPEC section 11). A shot leaves, and follows.
                if (basic.ProjectileSpeedMmPerSec > 0)
                {
                    world.FireFollowingShot(hero, windup.CastId, windup.TargetId, critBp: critBp);
                    if (hero.ForSpecs is SpecHero archer && SpecRules.TakesTwin(archer, windup.StartTick)) world.FireFollowingShot(hero, world.TakeCastId(), windup.TargetId, isSecond: true);
                    continue;
                }

                if (world.TryFind(windup.TargetId, out UnitInfo target)
                    && Ranges.InRange(hero.Position, target.Place, rangeMm + target.MoreReachMm + (target.IsHero ? HeroReleaseGraceMm : ReleaseGraceMm)))
                    tick.Hits.Add(new PendingHit(windup.CastId, hero.EntityId, windup.TargetId, hero.BasicDamage,
                        hero.AttackerBp, toSource: hero.Position - target.Place, way: HitWay.Basic, distanceSquared: (hero.Position - target.Place).LengthSquared, critBp: critBp));
                else
                    tick.AddEvent(world, SimEventKind.Miss, windup.CastId, hero.EntityId, windup.TargetId);
            }
        }

        /// <summary>The dice are thrown when a basic is released (ruling R123), and a miss is spent too. A gate feels no crit, so he throws none at it.</summary>
        /// <returns>What the crit does, 0 for none.</returns>
        private int CritOf(WorldState world, HeroState hero, int targetId)
        {
            if (!(hero.Sheet is StatSheet sheet) || EntityIds.IsStructure(targetId)) return 0;
            var (next, isCrit) = hero.Crits.Release(world.Seed, DiceOf(hero), sheet[StatKind.CritChance]);
            hero.Crits = next;
            return isCrit ? PassiveRules.CritBp(hero.Owned) : 0;
        }

        public void ResolveHits(WorldState world, TickData tick)
        {
            bool hasPulse = ItemHits.HasPulse(world);
            if (tick.Hits.Count > 0 || tick.Heals.Count > 0 || hasPulse) ResolveAll(world, tick, hasPulse);
            BreakCamps(world, tick);
            Marks.Settle(world, tick);
        }

        private void ResolveAll(WorldState world, TickData tick, bool hasPulse)
        {
            Sort(tick.Hits);

            // Who dies in here still saw the camp when all of this happened. So nobody's sight may depend on the order of the hits.
            int blueSees = CampsSeenBy(world, tick, Team.Blue), redSees = CampsSeenBy(world, tick, Team.Red);
            var ledger = new HitLedger();
            SpecHits? specs = null;
            ItemHits? items = null;
            if (hasPulse) (items = new ItemHits(world, ledger)).Pulse(world);
            for (int i = 0; i < tick.Hits.Count; i++)
            {
                PendingHit hit = tick.Hits[i];
                if (world.FindHero(hit.TargetId) is HeroState target)
                {
                    if (!target.IsAlive || world.Tick < target.ImmuneEndTick) continue;
                    Resolve(world, tick, hit, target, ledger, specs ??= new SpecHits(world, ledger), items ??= new ItemHits(world, ledger));
                    if (!target.IsAlive) tick.Deaths.Add(new UnitDeath(target.EntityId, UnitKind.Hero, target.Team, target.Position, hit.CastId, hit.SourceId));
                }
                else if (EntityIds.IsMinion(hit.TargetId)) HitMinion(world, tick, ledger, hit);
                else if (EntityIds.IsStructure(hit.TargetId)) HitStructure(world, tick, ledger, hit);
                else if (EntityIds.IsCamp(hit.TargetId)) HitCamp(world, tick, ledger, hit, blueSees, redSees);
            }
            Heals.Resolve(world, tick);
            ledger.Close(world, tick, items ?? new ItemHits(world, ledger));
            // What was on him is gone, and so are the stacks that an arrow of his still brought him.
            foreach (var hero in world.Heroes) if (!hero.IsAlive) hero.Passives.Fall();
        }

        /// <summary>
        /// Whose attack was blocked goes to its knees (ruling R83). Only after all hits, so that a hit on the same tick counts the same whether it
        /// comes before the block or after it.
        /// </summary>
        private static void BreakCamps(WorldState world, TickData tick)
        {
            for (int e = 0; e < tick.Events.Count; e++)
            {
                SimEvent blocked = tick.Events[e];
                int index = blocked.SourceId - EntityIds.FirstCamp;
                if (blocked.Kind != SimEventKind.Blocked || !EntityIds.IsCamp(blocked.SourceId) || index >= world.Camps.Length) continue;
                ref Camp camp = ref world.Camps[index];
                // No tell runs here that a screen would have to forget: each of its attacks has landed before it starts the next one.
                camp.State = camp.State.Break(world.Tick);
            }
        }

        /// <summary>
        /// By moment, cast and target. Should two still be equal, the one that was added first comes first. List.Sort would leave that open, and
        /// the server and Unity could then differ. The lists are short.
        /// </summary>
        private static void Sort(List<PendingHit> hits)
        {
            for (int i = 1; i < hits.Count; i++)
            {
                PendingHit hit = hits[i];
                int place = i;
                for (; place > 0 && Compare(hits[place - 1], hit) > 0; place--) hits[place] = hits[place - 1];
                hits[place] = hit;
            }
        }

        private static int Compare(in PendingHit a, in PendingHit b)
        {
            int order = a.Time.CompareTo(b.Time);
            if (order == 0) order = a.CastId.CompareTo(b.CastId);
            return order != 0 ? order : a.TargetId.CompareTo(b.TargetId);
        }

        private static void Resolve(WorldState world, TickData tick, in PendingHit hit, HeroState target, HitLedger ledger, SpecHits specs, ItemHits items)
        {
            int takenBp = Blocks.TakenBp(target, hit);
            int before = hit.Wave == WaveKind.None ? hit.BaseDamage : StatFormulas.OfHealth(target.MaxHp, hit.Wave == WaveKind.Strike ? SmithWaves.StrikeBp : SmithWaves.ReturnBp);
            var change = specs.Before(world, hit, target, out bool hasSpecs);
            int critBp = change.CritBp > 0 ? change.CritBp : hit.CritBp;
            if (critBp > 0) before = StatFormulas.Crit(before, critBp);
            // A bonus for a block does not multiply a crit that he has earned. There is no other bonus than that one.
            int attackerBp = Math.Max(0, (change.IgnoresBlockBonus ? DamageFormula.FullBp : hit.AttackerBp) + change.AttackerBp);
            int resist = ResistAgainst(world.FindHero(hit.SourceId), target, hit.Kind, change.ArmorPenetrationBp);
            // What he stops counts before his armor, or buying armor would make a good block pay less (ruling R117).
            int stopped = StatFormulas.Damage(before, attackerBp, takenBp, 0);
            if (hit.CanBeBlocked && TryBlock(world, tick, target, hit, stopped))
            {
                tick.AddEvent(world, SimEventKind.Blocked, hit.CastId, hit.SourceId, hit.TargetId, stopped);
                if (hasSpecs) specs.Blocked(world, hit, target);
                items.Blocked(world, tick, hit, target);
                // A share may come through. What else the hit does stays with the guard.
                int through = (int)((long)before * change.ThroughGuardBp / DamageFormula.FullBp);
                if (through == 0) return;
                int left = Hurt(world, tick, hit, target, StatFormulas.Damage(through, attackerBp, DamageFormula.FullBp - items.OathBp(target, hit.Kind), resist), critBp > 0);
                specs.After(world, tick, hit, target, through, left);
                return;
            }
            // His items after his spec. All that adds to one side is added up, and what they add to the hit itself counts after the crit.
            var item = items.Before(world, tick, hit, target);
            takenBp = Math.Max(0, takenBp - item.TargetBp - items.OathBp(target, hit.Kind));
            int moreBp = Math.Max(0, (item.IsMoreApart ? DamageFormula.FullBp : hit.AttackerBp) + change.AttackerBp + item.AttackerBp), all = before + item.MoreDamage;
            attackerBp = Math.Max(0, attackerBp + item.AttackerBp);
            var (own, more) = items.Share(world, hit, target, item.IsMoreApart ? before : all, attackerBp, item.IsMoreApart ? item.MoreDamage : 0, moreBp);
            int damage = StatFormulas.Damage(own, attackerBp, takenBp, resist) + (more == 0 ? 0 : StatFormulas.Damage(more, moreBp, takenBp, resist));
            int lost = Hurt(world, tick, hit, target, damage, critBp > 0);
            if (hasSpecs) specs.After(world, tick, hit, target, all, lost);
            items.After(world, tick, hit, target);
            ItemHits.Steal(world, ledger, hit, lost);
            if (target.IsAlive && hit.MarkTicks > 0) tick.Marking.Add(hit);
            // Whoever is steady now is neither slowed nor held nor pushed.
            if (!target.IsAlive || target.ForSpecs is SpecHero me && SpecRules.IsSteady(me, world.Tick)) return;

            if (hit.Status is HitStatus status)
            {
                // Tenacity is not for slows.
                int ticks = status.Kind == StatusKind.Slow ? status.Ticks : StatFormulas.HeldTicks(status.Ticks, target.Sheet?[StatKind.Tenacity] ?? 0);
                if (ticks > 0)
                {
                    HeroEffects.AddStatus(target, new Status(status.Kind, hit.SourceId, status.AmountBp, world.Tick + ticks));
                    tick.AddEvent(world, SimEventKind.StatusApplied, hit.CastId, hit.SourceId, hit.TargetId, (int)status.Kind);
                }
            }
            HitPush? pushed = hit.Wave == WaveKind.None ? hit.Push : new HitPush(Direction.From(-hit.ToSource), SmithWaves.PushMm);
            if (!(pushed is HitPush push)) return;
            HeroEffects.Push(target, push, tick.Terrain, world.Tick);
            tick.Pushed.Add(target.EntityId);
        }

        /// <summary>The armor or magic resist that counts, with the penetration of the attacker's items and of his spec added up.</summary>
        /// <param name="source">Null for anybody who is no hero.</param>
        internal static int ResistAgainst(HeroState? source, HeroState target, HitKind kind, int specBp = 0)
        {
            var sheet = source?.Sheet;
            int resist = target.ResistTo(kind);
            return kind == HitKind.Physical ? StatFormulas.ResistThatCounts(resist, specBp + (sheet?[StatKind.ArmorPenetration] ?? 0), sheet?[StatKind.Lethality] ?? 0)
                : StatFormulas.ResistThatCounts(resist, sheet?[StatKind.MagicPenetration] ?? 0, 0);
        }

        /// <summary>Out of his shields first, then his health. Unfallen helps him at once, so against the next hit of the same tick too.</summary>
        /// <returns>The health it took.</returns>
        internal static int Hurt(WorldState world, TickData tick, in PendingHit hit, HeroState target, int damage, bool isCrit = false)
        {
            var how = (isCrit ? SimEventFlags.Crit : SimEventFlags.None) | (hit.Way == HitWay.Passive ? SimEventFlags.Passive : SimEventFlags.None);
            int shielded = HeroEffects.TakeFromShields(target, damage);
            if (shielded > 0) tick.AddEvent(world, SimEventKind.ShieldDamaged, hit.CastId, hit.SourceId, hit.TargetId, shielded, how);

            int removed = Math.Min(damage - shielded, hit.Wave == WaveKind.Return ? target.Hp - 1 : target.Hp);
            if (removed > 0)
            {
                target.Hp -= removed;
                tick.AddEvent(world, SimEventKind.Damage, hit.CastId, hit.SourceId, hit.TargetId, removed,
                    target.IsAlive ? how : how | SimEventFlags.Lethal);

                if (target.IsAlive && (long)target.Hp * DamageFormula.FullBp < (long)target.MaxHp * hit.ExecuteBelowBp)
                {
                    int left = target.Hp;
                    target.Hp = 0;
                    tick.AddEvent(world, SimEventKind.Executed, hit.CastId, hit.SourceId, hit.TargetId, left, SimEventFlags.Lethal);
                    removed += left;
                }
                if (target.IsAlive && target.ForItems is ItemHero me)
                {
                    var shield = PassiveRules.Hurt(world.Tick, me, target.Hp);
                    if (shield.Amount > 0) HeroEffects.GiveShield(world, tick, target, hit.CastId, target.EntityId, shield.Amount, shield.Ticks);
                }
            }
            return removed;
        }

        // For minions, structures and camps their own rules say what a hit does. They have no guard, no shields and no statuses, and
        // nothing pushes or executes them. Of items they feel crits, and lifesteal works on them.

        private static void HitMinion(WorldState world, TickData tick, HitLedger ledger, in PendingHit hit)
        {
            int index = world.IndexOfMinion(hit.TargetId);
            if (index < 0 || !world.Minions[index].IsAlive) return;
            ref Minion target = ref world.Minions[index];
            var done = target.State.Hit(world.Tick, StatFormulas.Damage(WithCrit(hit), AttackerBpOnUnit(world, hit), DamageFormula.FullBp, ExtraHealth(world, hit, target.Kind)));
            target.State = done.Next;
            AddDamage(world, tick, ledger, hit, done.Taken, done.IsLast);
            if (done.IsLast) tick.Deaths.Add(new UnitDeath(target.Id, target.Kind, target.Team, target.Place, hit.CastId, hit.SourceId));
        }

        /// <summary>Only basics get here: strikes and straight shots leave structures out (SPEC section 05). Its armor is for heroes: minions hit it as hard as ever.</summary>
        private void HitStructure(WorldState world, TickData tick, HitLedger ledger, in PendingHit hit)
        {
            int index = hit.TargetId - EntityIds.FirstStructure;
            if (index >= world.Structures.Length || !world.Structures[index].IsAlive) return;
            ref Structure target = ref world.Structures[index];
            var done = target.State.Hit(world.Tick, hit.BaseDamage, AttackerBpOnUnit(world, hit), UnitGrowth.GateArmorAgainst(hit.SourceId, world.Tick, GateArmorPerMinute));
            target.State = done.Next;
            AddDamage(world, tick, ledger, hit, done.Taken, done.IsLast);
            if (done.IsLast) tick.Deaths.Add(new UnitDeath(target.Id, target.Kind, target.Team, target.Place, hit.CastId, hit.SourceId));
        }

        /// <summary>Of the camps with a hit on this tick, those that the team sees now. One bit for each, by its place in the list.</summary>
        private static int CampsSeenBy(WorldState world, TickData tick, Team team)
        {
            int looked = 0, seen = 0;
            foreach (var hit in tick.Hits)
            {
                int index = hit.TargetId - EntityIds.FirstCamp;
                if (!EntityIds.IsCamp(hit.TargetId) || index >= world.Camps.Length || (looked & 1 << index) != 0) continue;
                looked |= 1 << index;
                if (TeamSight.Sees(world, tick.Sight, team, world.Camps[index].Place)) seen |= 1 << index;
            }
            return seen;
        }

        /// <summary>
        /// Only heroes hurt camps, and only from inside the ring (ruling R89). What counts is where he stands when it lands, and for a dead one where he
        /// fell: he lies there until he returns, and no shot flies that long.
        /// </summary>
        private static void HitCamp(WorldState world, TickData tick, HitLedger ledger, in PendingHit hit, int blueSees, int redSees)
        {
            int index = hit.TargetId - EntityIds.FirstCamp;
            if (index >= world.Camps.Length || !world.Camps[index].IsAlive || !HurtsCamp(world, world.Camps[index].State, hit)) return;
            ref Camp target = ref world.Camps[index];
            int damage = StatFormulas.Damage(WithCrit(hit), AttackerBpOnUnit(world, hit), (int)((long)hit.CampBp * target.State.TakenBp / DamageFormula.FullBp), ExtraHealth(world, hit, UnitKind.Camp));
            int hp = target.State.Hp;
            bool wasCalm = target.State.Mode == CampMode.Calm;
            target.State = target.State.Hit(world.Tick, hit.SourceId, damage, (blueSees & 1 << index) != 0, (redSees & 1 << index) != 0).Next;
            AddDamage(world, tick, ledger, hit, Math.Min(damage, hp), !target.State.IsHere);
            if (wasCalm && target.State.Mode == CampMode.Fighting) tick.Announce(world, MatchEventKind.CampWoke, target.Id, hit.SourceId);
            if (!target.State.IsHere) tick.Deaths.Add(DeathOfCamp(world, tick, hit, target));
        }

        private static bool HurtsCamp(WorldState world, CampState camp, in PendingHit hit) =>
            world.FindHero(hit.SourceId) is HeroState hero && camp.IsInRing(hero.Position);

        /// <summary>
        /// Both teams can hit a camp at the same moment, and then the order of the cast ids would always favour the west. So a kill that
        /// had hits of both is shared: by the first hero of each team who landed one at that moment.
        /// </summary>
        private static UnitDeath DeathOfCamp(WorldState world, TickData tick, in PendingHit last, in Camp dead)
        {
            int blue = EntityIds.None, red = EntityIds.None;
            foreach (var hit in tick.Hits)
            {
                if (hit.TargetId != dead.Id || hit.Time != last.Time || !HurtsCamp(world, dead.State, hit)) continue;
                var hero = world.FindHero(hit.SourceId)!;
                if (hero.Team == Team.Blue && blue == EntityIds.None) blue = hero.EntityId;
                if (hero.Team == Team.Red && red == EntityIds.None) red = hero.EntityId;
            }
            return blue != EntityIds.None && red != EntityIds.None
                ? new UnitDeath(dead.Id, UnitKind.Camp, null, dead.Place, last.CastId, blue, red)
                : new UnitDeath(dead.Id, UnitKind.Camp, null, dead.Place, last.CastId, last.SourceId);
        }

        /// <summary>Units grow with the match, and only the hits of heroes meet that: waves push each other as ever (<see cref="UnitGrowth"/>).</summary>
        private static int ExtraHealth(WorldState world, in PendingHit hit, UnitKind target) =>
            EntityIds.IsHero(hit.SourceId) ? UnitGrowth.ExtraHealthPercent(target, world.Tick) : 0;

        /// <summary>With what the attacker's spec makes of every hit of his, whomever it meets.</summary>
        private static int AttackerBpOnUnit(WorldState world, in PendingHit hit) =>
            hit.AttackerBp + (world.FindHero(hit.SourceId) is HeroState hero ? SpecRules.AttackerBp(hero.Spec, hit.Way, hit.DistanceSquared, onHero: false) : 0);

        private static int WithCrit(in PendingHit hit) => hit.CritBp > 0 ? StatFormulas.Crit(hit.BaseDamage, hit.CritBp) : hit.BaseDamage;

        private static void AddDamage(WorldState world, TickData tick, HitLedger ledger, in PendingHit hit, int taken, bool isLast)
        {
            if (taken == 0) return;
            tick.AddEvent(world, SimEventKind.Damage, hit.CastId, hit.SourceId, hit.TargetId, taken, (isLast ? SimEventFlags.Lethal : SimEventFlags.None) | (hit.CritBp > 0 ? SimEventFlags.Crit : SimEventFlags.None));
            ItemHits.Steal(world, ledger, hit, taken);
        }

        /// <summary>
        /// Uses up an open guard if the hit comes from its front, and turns the damage into a bonus if a hero dealt it. One that is held stays
        /// open, and its bonus counts all that it has blocked (ruling R101). The new bonus always takes the place of the old one, so a block too small for a step leaves none. The speed of a guard does not depend on
        /// the damage. Blocking a minion, a camp or a wave that was thrown back gives nothing (SPEC sections 10 and 12) and takes nothing away.
        /// </summary>
        private static bool TryBlock(WorldState world, TickData tick, HeroState target, in PendingHit hit, int damage)
        {
            if (!(target.Guard is GuardWindow open) || !(target.Def.W?.Guard is GuardDef guard)) return false;
            if ((open.HasBlocked && guard.LaterTakenBp > 0) || !Blocks.IsInFront(open, guard, hit)) return false;

            // Of the Smith's waves the first is worth a bonus. What a block has thrown back is worth nothing any more.
            bool isRewarded = hit.Wave == WaveKind.None ? EntityIds.IsHero(hit.SourceId) : hit.Wave == WaveKind.Strike;
            long blocked = open.Absorbed + (isRewarded ? damage : 0);
            target.Guard = guard.IsHeld ? new GuardWindow(open.EndTick, open.Facing, blocked, hasBlocked: true) : (GuardWindow?)null;
            if (hit.Wave == WaveKind.Strike) SmithStage.Keep(world, tick, world.SmithMemory.Block(world.Tick, target.EntityId, target.Position, open.Facing));
            if (!isRewarded) return true;
            long bonusBp = Math.Min(guard.MaxBonusBp, blocked / guard.DamagePerStep * guard.BonusBpPerStep);
            target.DamageBuff = bonusBp > 0 ? new DamageBuff((int)bonusBp, world.Tick + guard.BuffTicks) : (DamageBuff?)null;
            if (guard.FreesFromSlows) target.Statuses = Array.FindAll(target.Statuses, s => s.Kind != StatusKind.Slow);
            if (guard.Heal > 0) tick.Heals.Add(new PendingHeal(hit.CastId, target.EntityId, target.EntityId, target.HealOf(guard.HealAmount, guard.Heal)));
            if (guard.Haste is HasteDef haste) HeroEffects.Hurry(target, haste.BonusBp, world.Tick + haste.Ticks);
            return true;
        }

        /// <summary>No hit and no timer. Does nothing without a windup.</summary>
        private static void CancelWindup(WorldState world, TickData tick, HeroState hero)
        {
            if (!(hero.Windup is AttackWindup windup)) return;
            hero.Windup = null;
            tick.AddEvent(world, SimEventKind.AttackCancelled, windup.CastId, hero.EntityId, windup.TargetId);
        }

        /// <summary>
        /// Whom this hero attacks now, as far as its team can see. A target that got out of sight is lost: the hero walks to where it was last
        /// seen (SPEC section 04), and nothing that happens to it out there changes that. Seen again before the hero is there, it is the
        /// target again. One that dies, leaves or goes home in sight ends the order.
        /// </summary>
        /// <returns>False when there is nobody to attack.</returns>
        private static bool Watch(WorldState world, TickData tick, HeroState hero, out UnitInfo target)
        {
            target = default;
            bool isLost = hero.LostTargetId != EntityIds.None;
            if (hero.Order != OrderKind.Attack && !isLost) return false;

            int id = isLost ? hero.LostTargetId : hero.OrderTargetId;
            bool exists = world.TryFind(id, out target);
            if (exists && TeamSight.Sees(world, tick.Sight, hero.Team, target))
            {
                if (!target.IsAlive || !target.IsHostileTo(hero.Team)) return EndOrder(hero);
                if (isLost) hero.MoveGoal = null;
                hero.Order = OrderKind.Attack;
                hero.OrderTargetId = id;
                hero.LostTargetId = EntityIds.None;
                hero.TargetSeenAt = target.Place;
                return true;
            }

            if (!isLost)
            {
                if (!exists) return EndOrder(hero); // it was still in sight when it went
                hero.Order = OrderKind.Move;
                hero.OrderTargetId = EntityIds.None;
                hero.LostTargetId = id;
            }
            else if (hero.Order != OrderKind.Move)
            {
                // Movement ended the walk: he has arrived, or cannot get there. A step ends nothing, or it would tell of someone unseen in his way.
                if (!hero.Windup.HasValue)
                {
                    hero.LostTargetId = EntityIds.None;
                    return false;
                }
                hero.Order = OrderKind.Move;
            }
            // Brush costs nobody the step: on open ground he would go the same way.
            hero.MoveGoal = hero.Windup.HasValue ? StepAfter(world, tick, hero, id, hero.TargetSeenAt) : hero.TargetSeenAt;
            return false;
        }

        /// <summary>True while a stun or its cast leaves this hero no choice.</summary>
        private static bool IsHeld(HeroState hero) => hero.CastWalkingBp == 0 || hero.Has(StatusKind.Stun);

        /// <summary>A hero that is held keeps its order until it can act again.</summary>
        /// <returns>Always false.</returns>
        private static bool EndOrder(HeroState hero)
        {
            if (IsHeld(hero)) return false;
            hero.Order = OrderKind.None;
            hero.OrderTargetId = EntityIds.None;
            hero.LostTargetId = EntityIds.None;
            hero.MoveGoal = null;
            return false;
        }

        /// <summary>A cast is none: afterwards the hero goes on with what it was doing. Neither is a recall: it takes away the old order itself.</summary>
        private static bool HasNewOrder(TickData tick, int seat)
        {
            foreach (var stamped in tick.Commands)
                if (stamped.Command.Seat == seat && !AbilitySlots.Of(stamped.Command.Verb).HasValue && stamped.Command.Verb != Verb.Recall) return true;
            return false;
        }

        /// <summary>
        /// Where to walk during a windup: after a hero who has got out of reach of a blow. Null to stand still, as with every other attack. Nobody asked
        /// for this walk, so it never leads away from him, not into anyone, and not into the reach of a hostile gate or core.
        /// </summary>
        /// <param name="place">Where the target is, or was last seen.</param>
        private static Vec2? StepAfter(WorldState world, TickData tick, HeroState hero, int targetId, Vec2 place)
        {
            if (hero.Def.Basic.ProjectileSpeedMmPerSec > 0 || EntityIds.IsMinion(targetId) || EntityIds.IsCamp(targetId) || EntityIds.IsStructure(targetId)) return null;
            if (!Direction.TryFrom(place - hero.Position, out Direction way)) return null;

            Vec2 now = hero.Position, next = now + way.Offset(HeroEffects.WalkingSpeed(hero) / Simulation.TicksPerSecond + 1);
            if (!tick.Terrain.FitsAlong(now, place, hero.Def.RadiusMm))
            {
                // Behind a corner: only this one step, along the wall as far as it brings him nearer. A search would find a way around the wall, away from him.
                place = next = tick.Terrain.SlideTo(now, next, hero.Def.RadiusMm);
                if (next == now) return null;
            }
            // Also into someone unseen. That he bumps into him on any other walk tells as much.
            foreach (var other in world.Heroes)
                if (other != hero && other.IsAlive && !Dashes.IsInTheAir(other, world.Tick) && WouldTouch(now, next, other.Position, hero.Def.RadiusMm + other.Def.RadiusMm)) return null;
            foreach (var structure in world.Structures)
            {
                if (!structure.IsAlive || structure.Team == hero.Team) continue;
                int reach = LaneNumbers.Of(structure.Kind).ReachMm;
                if (!Ranges.InRange(now, structure.Place, reach) && Ranges.InRange(next, structure.Place, reach)) return null;
            }
            return place;
        }

        /// <summary>A step into someone. One away from him is none, even when the two already touch.</summary>
        private static bool WouldTouch(Vec2 now, Vec2 next, Vec2 body, int reachMm) =>
            Separation.Overlap(next, body, reachMm) && (next - body).LengthSquared < (now - body).LengthSquared;

        private static void Pursue(WorldState world, TickData tick, HeroState hero, in UnitInfo target)
        {
            bool inRange = Ranges.InRange(hero.Position, target.Place, hero.BasicRangeMm(world.Tick) + target.MoreReachMm);
            // An archer walks into the ring of a camp too. From outside he would shoot for nothing (ruling R89).
            if (target.Kind == UnitKind.Camp && !world.Camps[target.Id - EntityIds.FirstCamp].State.IsInRing(hero.Position)) inRange = false;
            hero.MoveGoal = inRange ? (Vec2?)null : hero.Windup.HasValue ? StepAfter(world, tick, hero, target.Id, target.Place) : target.Place;
            // A cast that waits comes first. A basic started now would only make it impossible (ruling R20).
            if (hero.Windup.HasValue || hero.Cast.HasValue || hero.BufferedCast.HasValue || !inRange || world.Tick < hero.AttackReadyTick) return;

            int castId = world.TakeCastId();
            hero.Windup = new AttackWindup(castId, target.Id, world.Tick, hero.WindupTicks);
            // On the very same spot there is nowhere to turn to.
            if (Direction.TryFrom(target.Place - hero.Position, out Direction facing)) hero.Facing = facing;
            tick.AddEvent(world, SimEventKind.AttackStarted, castId, hero.EntityId, target.Id);
        }
    }
}
