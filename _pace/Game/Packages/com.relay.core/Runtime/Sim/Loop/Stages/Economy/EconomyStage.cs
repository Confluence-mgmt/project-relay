using System;

namespace Relay.Sim
{
    /// <summary>
    /// Gold, ranks, fountains, death and return. When each part runs and what it may change is in Stages.cs. The numbers are in
    /// Sim/Match and <see cref="FountainRules"/>.
    /// </summary>
    public sealed class EconomyStage : IEconomyStage
    {
        /// <summary>2 s in which nothing hurts a hero that came back (SPEC section 07).</summary>
        public const int ImmuneTicks = 2 * Simulation.TicksPerSecond;

        /// <summary>In a crowd a push can leave a gap. More than enough for that.</summary>
        private const int PushedApartMm = 500;

        public void ReturnHeroes(WorldState world, TickData tick)
        {
            var memory = world.EconomyMemory;
            foreach (var hero in world.Heroes)
            {
                int returnTick = memory.ReturnTickOf(hero.Seat);
                if (hero.IsAlive || returnTick == 0 || world.Tick < returnTick) continue;

                memory.SetReturnTick(hero.Seat, 0);
                hero.Hp = hero.MaxHp;
                hero.Shields = Array.Empty<Shield>();
                hero.Statuses = Array.Empty<Status>();
                hero.DamageBuff = null;
                hero.BrushRevealEndTick = 0;
                hero.ImmuneEndTick = world.Tick + ImmuneTicks;
                hero.Facing = Crossroads.StartFacingOf(hero.Seat);
                tick.Teleport(hero, Crossroads.SpawnOf(hero.Seat));
                tick.Announce(world, MatchEventKind.Spawned, hero.EntityId, place: hero.Position, team: hero.Team);
            }
        }

        public void RunFountains(WorldState world, TickData tick)
        {
            if (!FountainRules.ActsOn(world.Tick)) return;
            RunFountain(world, tick, Team.Blue);
            RunFountain(world, tick, Team.Red);
        }

        private static void RunFountain(WorldState world, TickData tick, Team owner)
        {
            Vec2 center = tick.Field!.Fountain(owner);
            int castId = 0;
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo unit = world.UnitAt(i);
                if (!unit.IsAlive || unit.IsStructure || !(unit.Team is Team team)) continue;

                var pulse = FountainRules.At(world.Tick, owner, center, new LaneUnit(unit.Id, unit.Kind, team, unit.Place), unit.Hp, unit.MaxHp);
                if (pulse.Damage > 0)
                {
                    if (castId == 0) castId = world.TakeCastId(); // one pulse is one attack, whoever stands in it
                    tick.Hits.Add(new PendingHit(castId, CoreOf(world, owner), unit.Id, pulse.Damage, toSource: center - unit.Place, canBeBlocked: false));
                }
                else if (pulse.Heal > 0 && world.FindHero(unit.Id) is HeroState hero)
                {
                    hero.Hp += pulse.Heal;
                    tick.Announce(world, MatchEventKind.Healed, unit.Id, CoreOf(world, owner), pulse.Heal);
                }
            }
        }

        private static int CoreOf(WorldState world, Team team)
        {
            for (int i = 0; i < world.Structures.Length; i++)
                if (world.Structures[i].Kind == UnitKind.Core && world.Structures[i].Team == team) return world.Structures[i].Id;
            throw new InvalidOperationException("Each team has one core.");
        }

        private readonly long[] _start = new long[6]; private readonly int[] _gold0 = new int[6];
        public void Settle(WorldState world, TickData tick)
        {
            NoteContacts(world, tick);
            for (int i=0;i<6;i++) { _start[i]=Tune.B[i]; _gold0[i]=world.EconomyMemory.GoldOf(i); }
            foreach (var death in tick.Deaths) PayFor(world, tick, death);
            for (int i=0;i<Tune.Wait.Count;i++) { var w=Tune.Wait[i]; if (world.Tick-Tune.Fight[w.Seat]<150) continue; Tune.Wait.RemoveAt(i--); long c=Tune.B[w.Seat]; if (w.Kind==2 && c>=0) continue; Tune.B[w.Seat]=c+(long)w.Gold*(w.Kind==1?(c<0?60:21):(c<0?84:140)); }

            Marks(world,tick);
            int passive = GoldRules.Passive(world.Tick);
            if (passive > 0)
                foreach (var hero in world.Heroes) Pay(world, tick, hero.EntityId, passive);

            // Only now, so that nothing on this tick depends on who was paid first.
            foreach (var hero in world.Heroes)
            {
                RaiseRank(world, tick, hero);
                EndImmunity(world, tick, hero);
            }
        }

        /// <summary>
        /// Remembers who hurt or controlled whom. A push that comes with no damage has no event, but no hero has one. What a guard
        /// blocked does not count.
        /// </summary>
        private static void NoteContacts(WorldState world, TickData tick)
        {
            foreach (var done in tick.Events)
            {
                bool isDamage = done.Kind == SimEventKind.Damage || done.Kind == SimEventKind.ShieldDamaged || done.Kind == SimEventKind.Executed;
                if (!isDamage && done.Kind != SimEventKind.StatusApplied) continue;
                // Who gives a friend something is no enemy.
                if (world.FindHero(done.SourceId) is HeroState source && world.FindHero(done.TargetId) is HeroState target && source.Team != target.Team)
                    { Tune.Fight[target.Seat]=Tune.Fight[source.Seat]=world.Tick; } if (false) {} if (world.FindHero(done.SourceId) is HeroState s1 && world.FindHero(done.TargetId) is HeroState t1 && s1.Team != t1.Team) world.EconomyMemory.AddContact(t1.Seat, new HeroContact(s1.EntityId, world.Tick, isDamage));
            }
        }

        private static void Marks(WorldState world, TickData tick) {
            if (Tune.MarkLocal==0) return;
            foreach (var s in world.Structures) { if (s.Kind!=UnitKind.Gate) continue; int i=s.Id-EntityIds.FirstStructure;
              int broken = s.State.Hp==0?4 : (Tune.GateHp-s.State.Hp)/(Tune.GateHp/4); 
              while (Tune.GateMark[i]<broken) { int m=++Tune.GateMark[i];
                if (m==4) { foreach (var h in world.Heroes) if (h.Team!=s.Team) { Pay(world,tick,h.EntityId,Tune.MarkLast,s.Id); Tune.GoldGates+=Tune.MarkLast; } }
                else { var near=new System.Collections.Generic.List<HeroState>(); foreach (var h in world.Heroes) if (h.Team!=s.Team&&h.IsAlive&&(h.Position-s.Place).LengthSquared<=12_000L*12_000) near.Add(h);
                  foreach (var h in near) { Pay(world,tick,h.EntityId,Tune.MarkLocal/near.Count,s.Id); Tune.GoldGates+=Tune.MarkLocal/near.Count; } } } }
        }
        private void PayFor(WorldState world, TickData tick, in UnitDeath death)
        {
            if (world.FindHero(death.VictimId) is HeroState victim)
            {
                PayForHero(world, tick, death, victim);
                return;
            }
            int gold = GoldRules.LastHit(death.Kind);
            if (gold!=0 && Tune.HalfMiss && death.Team is Team lost && !EntityIds.IsHero(death.KillerId)) {
                HeroState? best=null; long bd=10_000L*10_000;
                foreach (var h in world.Heroes) { long d=(h.Position-death.Place).LengthSquared; if (h.IsAlive && h.Team!=lost && d<=bd) {best=h;bd=d;} }
                if (best!=null) { Pay(world,tick,best.EntityId,gold/2,death.VictimId); Tune.Wait.Add((best.Seat,gold/2,1)); Tune.GoldHalf+=gold/2; } return; }
            if (gold == 0 || !EntityIds.IsHero(death.KillerId)) return;
            if (death.RivalId != EntityIds.None)
            {
                gold = GoldRules.SharedLastHit(death.Kind);
                Pay(world, tick, death.RivalId, gold, death.VictimId);
            }
            Pay(world, tick, death.KillerId, gold, death.VictimId); Tune.Wait.Add((death.KillerId-1,gold,1));
        }

        private void PayForHero(WorldState world, TickData tick, in UnitDeath death, HeroState victim)
        {
            var memory = world.EconomyMemory;
            var contacts = memory.ContactsOf(victim.Seat);
            int taker = TakedownRules.TakerOf(world.Tick, EntityIds.IsHero(death.KillerId) ? death.KillerId : EntityIds.None, contacts);
            if (!Tune.Price) {
            if (taker != EntityIds.None) Pay(world, tick, taker, GoldRules.LastHit(UnitKind.Hero), victim.EntityId);
            foreach (var share in TakedownRules.Assists(world.Tick, taker, contacts)) Pay(world, tick, share.HeroId, share.Gold, victim.EntityId); }
            else if (taker != EntityIds.None) {
                long was = _start[victim.Seat]; int b0 = (int)(was / 420), shut = 0;
                if (b0 > 40) { int cut = 0; if (world.Tick >= 5400) { long own=0, foe=0; for (int i=0;i<6;i++) if (Crossroads.TeamOf(i)==victim.Team) own+=_gold0[i]; else foe+=_gold0[i]; long d=100*(own-foe); cut = d<2*foe?100:d<4*foe?90:d<6*foe?60:d<8*foe?30:0; } shut = Math.Min(280,b0-40)*(100-cut)/100; }
                int basis = was < 0 ? Math.Max(20, 120 + (int)((was-419)/420)) : 120, pay = basis + shut, pool = Math.Min(60, pay/2), given = pay;
                Pay(world, tick, taker, pay, victim.EntityId); Tune.Wait.Add((taker-1, basis, 0)); if (shut>0) Tune.Wait.Add((taker-1, shut, 2));
                var help = TakedownRules.Assists(world.Tick, taker, contacts); for (int i=0;i<help.Length;i++) { int g = pool/help.Length + (i==0?pool%help.Length:0); Pay(world,tick,help[i].HeroId,g,victim.EntityId); Tune.Wait.Add((help[i].HeroId-1,g,0)); given+=g; }
                Tune.B[victim.Seat] = b0 > 40 ? Math.Max(0, was-320*420) : Math.Max(-100*420, was-given*120L);
                Tune.Kills++; if (shut>0) { Tune.Shut++; Tune.GoldBounty += shut; } }
            memory.ForgetContacts(victim.Seat);

            int returnTick = world.Tick + RespawnRules.WaitTicks(world.Tick);
            memory.SetReturnTick(victim.Seat, returnTick);
            tick.Announce(world, MatchEventKind.HeroFell, victim.EntityId, amount: returnTick);
        }

        /// <summary>The dead are paid too.</summary>
        private static void Pay(WorldState world, TickData tick, int heroId, int gold, int forId = EntityIds.None)
        {
            world.EconomyMemory.AddGold(world.FindHero(heroId)!.Seat, gold);
            tick.Announce(world, MatchEventKind.GoldEarned, heroId, forId, gold);
        }

        private static void RaiseRank(WorldState world, TickData tick, HeroState hero)
        {
            int rank = RankRules.RankOf(world.EconomyMemory.GoldOf(hero.Seat));
            if (rank <= hero.Rank) return;
            hero.Hp = RankRules.HpAfterRankChange(hero.Hp, hero.Rank, rank);
            hero.Rank = rank;
            tick.Announce(world, MatchEventKind.RankReached, hero.EntityId, amount: rank);
        }

        /// <summary>
        /// It ends early for a hero that attacks or leaves the fountain by itself (ruling R53). This tick is still safe, the next one is not. The windup of an
        /// attack is longer than that, so nobody hits from safety.
        /// </summary>
        private static void EndImmunity(WorldState world, TickData tick, HeroState hero)
        {
            if (!hero.IsAlive || world.Tick >= hero.ImmuneEndTick) return;
            if (HasAttacked(tick, hero) || HasLeft(world, tick, hero)) hero.ImmuneEndTick = world.Tick;
        }

        /// <summary>
        /// It is outside, and its own walk or dash of this tick led out or further away. Whom an enemy shoved out has not left, until he goes on by himself.
        /// </summary>
        private static bool HasLeft(WorldState world, TickData tick, HeroState hero)
        {
            Vec2 center = tick.Field!.Fountain(hero.Team), start = tick.StartPositions[hero.Seat];
            if (Ranges.InRange(center, hero.Position, FountainRules.RadiusMm)) return false;
            Vec2 own = OwnStep(world, hero, start);
            return !Ranges.InRange(center, own, FountainRules.RadiusMm) && (own - center).LengthSquared > (start - center).LengthSquared;
        }

        /// <summary>Where its own walk or dash of this tick would have taken it from here, had nobody pushed it.</summary>
        private static Vec2 OwnStep(WorldState world, HeroState hero, Vec2 start)
        {
            if (!CanHaveBeenPushed(world, hero)) return hero.Position;
            if (hero.Cast is ActiveCast cast && hero.Def.Ability(cast.Slot)?.Dash is DashDef dash && dash.MovesOn(world.Tick - cast.StartTick))
                return start + dash.StepOn(world.Tick - cast.StartTick, cast.Aim);
            // Movement forgets the goal on arrival. With someone this near, that last step counts as a push, in his favour.
            if (!(hero.MoveGoal is Vec2 goal) || !hero.CanWalk) return start;
            Vec2 way = (hero.Route.Length > 0 ? hero.Route[0] : goal) - start;
            int step = HeroEffects.WalkingSpeed(hero) / Simulation.TicksPerSecond;
            return Direction.TryFrom(way, out Direction toward) && !Ranges.InRange(default, way, step) ? start + toward.Offset(step) : start + way;
        }

        /// <summary>Only bodies push who is immune, and after that they still stand next to each other.</summary>
        private static bool CanHaveBeenPushed(WorldState world, HeroState hero)
        {
            foreach (var other in world.Heroes)
                if (other != hero && other.IsAlive && Ranges.InRange(hero.Position, other.Position, hero.Def.RadiusMm + other.Def.RadiusMm + PushedApartMm)) return true;
            return false;
        }

        /// <summary>It started a basic, or an ability that hurts. A guard or a dash is no attack.</summary>
        private static bool HasAttacked(TickData tick, HeroState hero)
        {
            foreach (var started in tick.Events)
            {
                if (started.SourceId != hero.EntityId) continue;
                if (started.Kind == SimEventKind.AttackStarted) return true;
                if (started.Kind != SimEventKind.CastStarted || !(hero.Def.Ability((AbilitySlot)started.Amount) is AbilityDef ability)) continue;
                if (ability.Strikes.HasValue || ability.Finisher.HasValue || ability.Shot.HasValue) return true;
            }
            return false;
        }
    }
}
