using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools.Playtest
{
    /// <summary>What someone remembers of a thing on the screen.</summary>
    internal readonly record struct Seen(int Id, UnitKind Kind, Vec2 Place, int Hp, int MaxHp, int Level = 1, HeroDef? Def = null, ActiveCast? Cast = null, int VictimId = 0)
    {
        public bool IsHero => Kind == UnitKind.Hero;
        public bool IsMinion => LaneNumbers.IsMinion(Kind);
        public double Share => (double)Hp / MaxHp;
    }

    /// <summary>One look at the screen, with the minimap in the corner.</summary>
    internal sealed record Look(int Tick, Seen Me, IReadOnlyList<Seen> Foes, IReadOnlyList<Seen> Friends)
    {
        public Seen? Find(int id) => Foes.Where(f => f.Id == id).Select(f => (Seen?)f).FirstOrDefault();
    }

    /// <summary>
    /// An average player with a mouse, written to be like a person and not to be good. It knows only what is on its screen or minimap, and knows it a quarter of a
    /// second late. Its hand needs time for every way of the cursor and ends a little beside the point: a click that misses a minion is a step into the lane. It
    /// thinks about three times a second, does not notice every button that is ready again, and is sometimes wrong about who would win.
    /// <para>It shares no code with the bots of the game: a mistake of theirs must not be a mistake here.</para>
    /// </summary>
    public sealed class Person
    {
        private const double ScreenHalfX = 17, ScreenHalfY = 11; // SPEC section 04
        private const int LookEvery = 3, LagTicks = 2, AnswerTicks = 7;           // 60 ms of line and server, the middle of ruling R90
        private const double JudgementHp = 30;                   // how far off he is about the HP of a minion
        private const double MinionWorth = 120;                  // HP, for the minions of a wave in a fight beside it
        private const double HullMm = 150;                       // a click this far beside a body still counts as on it

        private sealed record Intent(Verb Verb, int TargetId, Func<Vec2> Goal, double SizeM, int Weight, AbilitySlot? Slot = null);

        private readonly PersonProfile _profile;
        private readonly Random _random;
        private readonly bool _isJungler;
        private readonly SmithLane _lane;
        private readonly List<Look> _looks = new();
        private readonly Queue<(int Tick, Verb Verb, int Target, Vec2 Aim)> _line = new();
        private readonly HashSet<int> _answered = new();
        private readonly int[] _noticed = new int[AbilitySlots.Count]; // the tick on which he notices that the button is ready

        private readonly int[] _pressedUntil = new int[AbilitySlots.Count]; // he knows that he has just pressed it
        private Intent? _intent;
        private int _doneTick, _nextThought, _nerveUntil, _nextWalkClick, _reactionTicks;
        private Vec2 _cursor; // from the hero, because the camera follows him
        private double _nerve = 1;
        private bool _isLeaving;
        private int _buyTick = -1, _nextBuy; // the one key of the shop, for the other hand

        /// <summary>Seats 1 and 4 go to the jungle, the others to their lanes.</summary>
        public Person(int seat, int seed, PersonProfile? profile = null)
        {
            Seat = seat;
            _profile = profile ?? new PersonProfile();
            _random = new Random(seed * 31 + seat);
            _isJungler = seat % 3 == 1;
            _lane = seat % 3 == 0 ? SmithLane.Upper : SmithLane.Lower;
            _reactionTicks = Ticks(_profile.DrawReaction(_random));
        }

        public int Seat { get; }
        public int Clicks { get; private set; }

        /// <summary>He wanted to hit something and clicked the ground beside it, or something else.</summary>
        public int Misclicks { get; private set; }

        public int Presses { get; private set; }

        /// <summary>Four seconds to read two cards. He takes what keeps him alive: the tough ones, and for an archer the longer bow.</summary>
        private const int ReadTicks = 4 * Simulation.TicksPerSecond;

        private static ChoiceSide Wanted(HeroState me) => me.Kit.Basic.ProjectileSpeedMmPerSec > 0 ? ChoiceSide.Right : ChoiceSide.Left;

        private static int Ticks(double seconds) => Math.Max(1, (int)Math.Round(seconds * Simulation.TicksPerSecond));

        /// <summary>Call it before every step. What comes back goes into that step.</summary>
        public Command? Play(WorldState world, MatchMap map)
        {
            var me = world.Heroes[Seat];
            int now = world.Tick;
            if (now % LookEvery == 0) Watch(world, map, me);
            if (map.Field != null && world.Choices.Offer(now, Seat) is ChoiceTier tier && now == ChoiceClock.OpenTick(tier) + ReadTicks)
                return new Command(Seat, world.Seats[Seat].LastSequence + 1, now, Verb.Choose, (tier == ChoiceTier.Upgrade ? 2 : 0) + (int)Wanted(me), 0, 0);
            if (!me.IsAlive)
            {
                _intent = null;
                _line.Clear();
                _isLeaving = false;
            }
            else
            {
                // A blow that is coming does not wait for the next thought.
                if (SeenNow(now) is Look look)
                {
                    if (Danger(look, me, now) is Intent answer) Take(answer, me, now);
                    if (now >= _nextThought && _intent == null) // one hand: it finishes what it has begun
                    {
                        _nextThought = now + 4 + _random.Next(6);
                        _reactionTicks = Ticks(_profile.DrawReaction(_random));
                        if (Decide(look, me, world, map, now) is Intent idea) Take(idea, me, now);
                    }
                }
                if (_intent is Intent due && now >= _doneTick) Click(due, world, map, me, now);
            }

            if (_buyTick < 0 && now >= _nextBuy && CanBuy(world, map, me))
            {
                Presses++;
                _buyTick = now + Ticks(0.2 + 0.5 * _random.NextDouble());
            }
            if (_buyTick >= 0 && now >= _buyTick)
            {
                (_buyTick, _nextBuy) = (-1, now + LagTicks + AnswerTicks);
                return new Command(Seat, world.Seats[Seat].LastSequence + 1, now, Verb.BuyNext, 0, 0, 0);
            }
            if (_line.Count == 0 || _line.Peek().Tick > now) return null;
            var order = _line.Dequeue();
            return new Command(Seat, world.Seats[Seat].LastSequence + 1, now, order.Verb, order.Target, order.Aim.X, order.Aim.Y);
        }

        // --- The shop. He buys what the key offers, as its button on the screen says.

        private static NextPurchase? Offer(WorldState world, HeroState me) => me.Def.Stats is HeroStats stats ? ShopAdvice.NextFor(stats, me.Bag, world.EconomyMemory.GoldOf(me.Seat), spec: me.Spec.Spec) : null;

        private static int Gold(WorldState world, HeroState me) => me.Bag.PocketGold(world.EconomyMemory.GoldOf(me.Seat));

        private static bool CanBuy(WorldState world, MatchMap map, HeroState me) =>
            map.Field is MatchField field && HeroBag.IsOpen(me.IsAlive, me.Position, field.Fountain(me.Team)) && Offer(world, me) is NextPurchase next && next.Price <= Gold(world, me);

        /// <summary>He goes home when a whole item is waiting for him, and not for parts.</summary>
        private static bool IsItemWaiting(WorldState world, HeroState me) => Offer(world, me) is NextPurchase next && next.Item == next.Goal && next.Price <= Gold(world, me);

        // --- Eyes

        private void Watch(WorldState world, MatchMap map, HeroState me)
        {
            var foes = new List<Seen>();
            var friends = new List<Seen>();
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo unit = world.UnitAt(i);
                if (!unit.IsAlive || unit.Id == me.EntityId) continue;
                bool isOwn = unit.Team == me.Team;
                Vec2 off = unit.Place - me.Position;
                bool isOnScreen = Math.Abs(off.X) <= ScreenHalfX * 1000 && Math.Abs(off.Y) <= ScreenHalfY * 1000;
                // Heroes and gates are also on the minimap. Minions elsewhere matter only for finding the own wave.
                if (!isOnScreen && unit.Kind == UnitKind.Camp || !isOnScreen && LaneNumbers.IsMinion(unit.Kind) && !isOwn) continue;
                if (!isOwn && !TeamSight.Sees(world, map.Sight, me.Team, unit)) continue;
                (isOwn ? friends : foes).Add(SeenAs(world, unit));
            }
            _looks.Add(new Look(world.Tick, SeenAs(world, world.UnitAt(Seat)), foes, friends));
            if (_looks.Count > 16) _looks.RemoveAt(0);
        }

        private static Seen SeenAs(WorldState world, in UnitInfo unit)
        {
            if (world.FindHero(unit.Id) is HeroState hero)
                return new Seen(unit.Id, unit.Kind, unit.Place, unit.Hp, unit.MaxHp, hero.Level, hero.Def, hero.Cast, hero.Windup?.TargetId ?? 0);
            return new Seen(unit.Id, unit.Kind, unit.Place, unit.Hp, unit.MaxHp);
        }

        /// <summary>What has reached his mind by now.</summary>
        private Look? SeenNow(int now)
        {
            for (int i = _looks.Count - 1; i >= 0; i--)
                if (_looks[i].Tick <= now - _reactionTicks) return _looks[i];
            return null;
        }

        /// <summary>Where it will be, as far as someone can feel that.</summary>
        private Vec2 Ahead(int id, int ticks)
        {
            var seen = _looks.Select(l => (l.Tick, Unit: l.Find(id))).Where(l => l.Unit.HasValue).ToArray();
            if (seen.Length == 0) return _cursor;
            var last = seen[^1];
            var older = seen[Math.Max(0, seen.Length - 4)];
            if (older.Tick == last.Tick) return last.Unit!.Value.Place;
            double lead = Math.Max(0, _profile.Lead + _profile.LeadSpread * PersonProfile.Gauss(_random)) * ticks / (last.Tick - older.Tick);
            Vec2 a = older.Unit!.Value.Place, b = last.Unit!.Value.Place;
            return new Vec2(b.X + (int)((b.X - a.X) * lead), b.Y + (int)((b.Y - a.Y) * lead));
        }

        /// <summary>HP a second, as the last second showed it.</summary>
        private double LossOf(Seen unit)
        {
            var first = _looks.Select(l => (l.Tick, Unit: l.Find(unit.Id))).FirstOrDefault(l => l.Unit.HasValue);
            var last = _looks[^1];
            return first.Unit is Seen then && last.Tick > first.Tick ? Math.Max(0, (then.Hp - unit.Hp) * 30.0 / (last.Tick - first.Tick)) : 0;
        }

        // --- Hands

        private void Take(Intent intent, HeroState me, int now)
        {
            if (_intent != null && _intent.Weight > intent.Weight) return;
            _intent = intent;
            if (intent.Verb == Verb.Recall || intent.SizeM <= 0)
            {
                _doneTick = now + 2;
                return;
            }
            Vec2 way = intent.Goal() - me.Position - _cursor;
            double metres = Math.Sqrt((double)way.X * way.X + (double)way.Y * way.Y) / 1000;
            // Nobody moves the cursor over more than the screen.
            metres = Math.Min(metres, ScreenHalfX);
            _doneTick = now + Ticks(_profile.MouseA + _profile.MouseB * Math.Log2(metres / intent.SizeM + 1));
        }

        private void Click(Intent intent, WorldState world, MatchMap map, HeroState me, int now)
        {
            _intent = null;
            Clicks++;
            Vec2 at = intent.Goal();
            double spread = Math.Max(0.1, intent.SizeM) * 1000 / 4.133;
            at = new Vec2(at.X + (int)(spread * PersonProfile.Gauss(_random)), at.Y + (int)(spread * PersonProfile.Gauss(_random)));
            _cursor = at - me.Position;
            _cursor = new Vec2(Math.Clamp(_cursor.X, -17_000, 17_000), Math.Clamp(_cursor.Y, -11_000, 11_000));

            if (intent.Slot is AbilitySlot slot)
            {
                Presses++;
                _pressedUntil[(int)slot] = now + LagTicks + AnswerTicks;
                _line.Enqueue((now + LagTicks, Verb.CastQ + (int)slot, EntityIds.None, _cursor));
            }
            else if (intent.Verb == Verb.Recall) _line.Enqueue((now + LagTicks, Verb.Recall, EntityIds.None, default));
            else if (intent.Verb == Verb.AttackTarget)
            {
                int hit = UnderTheCursor(world, map, me, me.Position + _cursor);
                if (hit != intent.TargetId) Misclicks++;
                if (hit != EntityIds.None) _line.Enqueue((now + LagTicks, Verb.AttackTarget, hit, default));
                else Walk(me.Position + _cursor);
            }
            else Walk(at); // far places are clicked on the minimap

            void Walk(Vec2 to) => _line.Enqueue((now + LagTicks, Verb.Move, EntityIds.None,
                new Vec2(Math.Clamp(to.X, -Crossroads.HalfWidthMm, Crossroads.HalfWidthMm), Math.Clamp(to.Y, -Crossroads.HalfHeightMm, Crossroads.HalfHeightMm))));
        }

        private static int UnderTheCursor(WorldState world, MatchMap map, HeroState me, Vec2 cursor)
        {
            int best = EntityIds.None;
            double nearest = double.MaxValue;
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo unit = world.UnitAt(i);
                if (!unit.IsAlive || !unit.IsHostileTo(me.Team)) continue;
                double far = Far(unit.Place, cursor);
                if (far * 1000 > unit.RadiusMm + HullMm || far >= nearest || !TeamSight.Sees(world, map.Sight, me.Team, unit)) continue;
                (best, nearest) = (unit.Id, far);
            }
            return best;
        }

        // --- Head

        private static double Far(Vec2 a, Vec2 b) => Math.Sqrt(((double)a.X - b.X) * ((double)a.X - b.X) + ((double)a.Y - b.Y) * ((double)a.Y - b.Y)) / 1000;

        private static double SizeOf(Seen unit) => unit.Kind switch
        {
            UnitKind.Hero or UnitKind.Camp => 1.0,
            UnitKind.Gate => 4,
            UnitKind.Core => 6,
            _ => 0.7,
        } + 2 * HullMm / 1000;

        private Intent Hit(Seen unit, int weight = 1) => new(Verb.AttackTarget, unit.Id, () => Ahead(unit.Id, Ticks(0.15)), SizeOf(unit), weight);

        private Intent Go(Vec2 to, int weight = 0) => new(Verb.Move, EntityIds.None, () => to, 3, weight);

        private Intent Cast(AbilitySlot slot, Func<Vec2> goal, int weight = 1) => new(Verb.CastQ + (int)slot, EntityIds.None, goal, 1, weight, slot);

        /// <summary>He looks at the buttons now and then, so he knows only after a while that one is back.</summary>
        private bool IsReady(HeroState me, AbilitySlot slot, int now)
        {
            int i = (int)slot;
            if (now < _pressedUntil[i]) return false;
            if (me.Def.Ability(slot) == null) return false;
            var state = me.Abilities[i];
            if (state.Charges == 0 || state.NextCastTick > now)
            {
                _noticed[i] = 0;
                return false;
            }
            if (_noticed[i] == 0) _noticed[i] = now + Ticks(0.1 + _profile.NoticeSeconds * _random.NextDouble());
            return now >= _noticed[i];
        }

        /// <summary>Someone on the screen casts at him: guard it, or step aside. He misses some of them, and does each only once.</summary>
        private Intent? Danger(Look look, HeroState me, int now)
        {
            foreach (var foe in look.Foes)
            {
                if (!(foe.Cast is ActiveCast cast) || foe.Def?.Ability(cast.Slot) is not AbilityDef ability) continue;
                int reach = Dodge.ReachOf(ability);
                if (reach == 0 || Far(foe.Place, look.Me.Place) * 1000 > reach + 1_500 || !Angles.WithinHalfAngle(cast.Aim, look.Me.Place - foe.Place, 45)) continue;
                if (!_answered.Add(cast.CastId) || _random.NextDouble() < _profile.Misses) continue;
                if (me.Def.W?.Guard != null && IsReady(me, AbilitySlot.W, now) && _random.NextDouble() < 0.7) return Cast(AbilitySlot.W, () => Ahead(foe.Id, 0), 3);
                // Out of the line of a shot, or of a blow that takes long. Running from quick fists only gives the other one free hits.
                if (!ability.Shot.HasValue && ButtonBench.PressTick(ability) < 12) continue;
                Vec2 aim = new Vec2(cast.Aim.X / 1000, cast.Aim.Y / 1000), off = look.Me.Place - foe.Place;
                long side = (long)aim.X * off.Y - (long)aim.Y * off.X;
                Vec2 step = side >= 0 ? new Vec2(-aim.Y * 4, aim.X * 4) : new Vec2(aim.Y * 4, -aim.X * 4);
                return Go(me.Position + step, 3);
            }
            return null;
        }

        private Intent? Decide(Look look, HeroState me, WorldState world, MatchMap map, int now)
        {
            if (now >= _nerveUntil) (_nerve, _nerveUntil) = (1 + _profile.Misjudges * PersonProfile.Gauss(_random), now + 300);
            var field = map.Field!;
            var foeTeam = me.Team == Team.Blue ? Team.Red : Team.Blue;
            Vec2 place = me.Position, fountain = field.Fountain(me.Team);
            var heroes = look.Foes.Where(f => f.IsHero).OrderBy(f => Far(f.Place, look.Me.Place)).ToArray();
            double nearest = heroes.Length == 0 ? 99 : Far(heroes[0].Place, look.Me.Place);
            double hp = look.Me.Share;

            // Home, when it is time.
            if (Far(place, fountain) < 4.5 && hp < 0.95) return me.Order == OrderKind.Move ? null : Go(fountain);
            bool isShopping = nearest > 14 && IsItemWaiting(world, me) && !look.Foes.Any(f => f.IsMinion && Far(f.Place, place) < 9);
            if (_isLeaving && hp > 0.8 && !isShopping) _isLeaving = false;
            if (isShopping) _isLeaving = true;
            if (hp < 0.28 || hp < 0.5 && nearest > 14) _isLeaving = true;
            if (_isLeaving)
            {
                if (nearest > 14 && !look.Foes.Any(f => f.IsMinion && Far(f.Place, place) < 7 || f.Kind is UnitKind.Gate or UnitKind.Core && Far(f.Place, place) < 13))
                    return me.RecallStartTick.HasValue ? null : new Intent(Verb.Recall, 0, () => me.Position, 0, 1);
                if (me.RecallStartTick.HasValue && nearest > 9) return null; // it may still work out
                return heroes.Length > 0 && nearest < 9 ? Flee(look, me, heroes[0], nearest, field, now) : WalkTo(Back(field, me.Team, place), me, now);
            }

            var gates = look.Foes.Where(f => f.Kind is UnitKind.Gate or UnitKind.Core).ToArray();
            bool IsUnderFire(Vec2 at) => gates.Any(g => Far(g.Place, at) < 11.5 && !look.Friends.Any(f => f.IsMinion && Far(f.Place, g.Place) < 9));

            // Fight, or keep away.
            var near = heroes.Where(f => Far(f.Place, look.Me.Place) < 9).ToArray();
            if (near.Length > 0)
            {
                // With a longer arm he may begin.
                double arm = me.Def.Basic.ProjectileSpeedMmPerSec > 0 && nearest > 3.5 ? 1.15 : 1;
                double mine = Strength(look.Me) * arm + look.Friends.Where(f => f.IsHero && Far(f.Place, look.Me.Place) < 9).Sum(Strength) + MinionWorth * look.Friends.Count(f => f.IsMinion && Far(f.Place, look.Me.Place) < 6);
                double theirs = near.Sum(Strength) + MinionWorth * look.Foes.Count(f => f.IsMinion && Far(f.Place, look.Me.Place) < 6);
                var prey = near.OrderBy(f => f.Hp + 80 * Far(f.Place, look.Me.Place)).First();
                if (IsUnderFire(prey.Place)) theirs *= prey.Hp < 2 * me.BasicDamage && nearest < 3 ? 1.3 : 4;
                if (mine * _nerve > theirs) return Fight(look, me, prey, now);
                if (theirs > mine * _nerve * 1.4 && nearest < 6.5 || nearest < 3.5) return Flee(look, me, prey, nearest, field, now);
            }

            // Nobody farms with an enemy hero beside him.
            if (nearest < 4.5) return Fight(look, me, heroes[0], now);

            if (_isJungler && Jungle(look, me, world, field, now, out var camp)) return camp;
            return Lane(look, me, field, foeTeam, gates, IsUnderFire, now);
        }

        /// <summary>
        /// Away, but not blindly: nobody outruns someone who is as fast and already hitting him. Then he uses his dash, makes for a gate that is near, or turns round.
        /// An archer shoots between the steps.
        /// </summary>
        private Intent? Flee(Look look, HeroState me, Seen foe, double far, MatchField field, int now)
        {
            Vec2 back = Back(field, me.Team, me.Position);
            if (far < 5 && me.Def.E?.Dash is DashDef dash && !dash.Hit.HasValue && me.Def.E.Leap == null && !look.Me.Cast.HasValue && IsReady(me, AbilitySlot.E, now))
                return Cast(AbilitySlot.E, () => Toward(me.Position, back, 5));
            bool isArcher = me.Def.Basic.ProjectileSpeedMmPerSec > 0;
            if (isArcher && now >= me.AttackReadyTick - 6 && far * 1000 < me.Def.Basic.RangeMm) return me.Order == OrderKind.Attack ? null : Hit(foe);
            bool isNearHelp = look.Friends.Any(f => f.Kind is UnitKind.Gate or UnitKind.Core && Far(f.Place, me.Position) < 16);
            if (far < 3 && !isNearHelp && !isArcher && (foe.Def?.SpeedWith(foe.Def.Stats?.At(foe.Level)) ?? 0) >= me.SpeedMmPerSec) return Fight(look, me, foe, now);
            return WalkTo(back, me, now);
        }

        private static double Strength(Seen hero) => hero.Hp * (1 + 0.05 * (hero.Level - 1));

        private Intent? Fight(Look look, HeroState me, Seen prey, int now)
        {
            double far = Far(prey.Place, look.Me.Place);
            bool isBusy = look.Me.Cast.HasValue;
            foreach (var slot in new[] { AbilitySlot.R, AbilitySlot.Q, AbilitySlot.E })
            {
                if (isBusy || !IsReady(me, slot, now) || _random.NextDouble() < _profile.Hesitates) continue;
                var ability = me.Def.Ability(slot)!;
                // He sees the diamond and the seconds on the button.
                if (ability.Leap.HasValue && (me.Mark?.TargetId != prey.Id || far > ability.Dash!.Value.DistanceMm / 1000.0) || ability.Echo.HasValue && !me.Trail.HasValue) continue;
                if (ability.Leap.HasValue || ability.Echo.HasValue) return Cast(slot, () => Ahead(prey.Id, 0));
                double reach = Dodge.ReachOf(ability) / 1000.0;
                if (slot == AbilitySlot.R && prey.Share > 0.65) continue;
                if (reach == 0 && (far < me.Def.Basic.RangeMm / 1000.0 + 1 || far > 7.5)) continue; // a dash only to get there
                if (reach > 0 && far > reach * (ability.Shot.HasValue ? 0.75 : 0.95)) continue;
                int flight = ButtonBench.PressTick(ability) + (ability.Shot is ShotDef s ? (int)(far * 30_000 / s.SpeedMmPerSec) : 0);
                return Cast(slot, () => Ahead(prey.Id, flight));
            }
            // An archer goes on shooting from where he is, and steps back from someone with fists.
            if (me.Def.Basic.ProjectileSpeedMmPerSec > 0 && far < 4 && now < me.AttackReadyTick - 6) return Go(Toward(me.Position, prey.Place, -3), 1);
            return me.Order == OrderKind.Attack && me.OrderTargetId == prey.Id ? null : Hit(prey);
        }

        /// <returns>False when there is no camp to go to, and then he helps a lane. True with nothing: he goes on with what he does.</returns>
        private bool Jungle(Look look, HeroState me, WorldState world, MatchField field, int now, out Intent? what)
        {
            what = null;
            // He knows from the timers and the map which own camp stands.
            int first = me.Team == Team.Blue ? 0 : 3;
            var up = Enumerable.Range(first, 3).Where(i => world.Camps[i].State.IsHere || world.Camps[i].State.SpawnTick - now < 150)
                .OrderBy(i => Far(field.Camps[i].Home, me.Position)).ToArray();
            if (up.Length == 0) return false;
            Vec2 home = field.Camps[up[0]].Home;
            int id = EntityIds.FirstCamp + up[0];
            if (!(look.Find(id) is Seen camp)) what = Far(home, me.Position) > 2.5 ? WalkTo(home, me, now) : null;
            else if (Far(camp.Place, me.Position) < 3 && !look.Me.Cast.HasValue && IsReady(me, AbilitySlot.Q, now)) what = Cast(AbilitySlot.Q, () => Ahead(id, 0));
            else if (me.Order != OrderKind.Attack || me.OrderTargetId != id) what = Hit(camp);
            return true;
        }

        private Intent? Lane(Look look, HeroState me, MatchField field, Team foeTeam, Seen[] gates, Func<Vec2, bool> isUnderFire, int now)
        {
            double out_ = me.Team == Team.Blue ? 1 : -1;
            int side = _lane == SmithLane.Upper ? 1 : -1;
            var wave = look.Foes.Where(f => f.IsMinion && Far(f.Place, me.Position) < 11).ToArray();
            double reach = me.Def.Basic.RangeMm / 1000.0;

            // A last hit, as well as he can judge it: a little early or a little late.
            int blow = me.BasicDamage * 100 / (100 + UnitGrowth.ExtraHealthPercent(UnitKind.MeleeMinion, now));
            foreach (var minion in wave.OrderBy(m => Far(m.Place, me.Position)))
            {
                if (Far(minion.Place, me.Position) > reach + 4 || isUnderFire(minion.Place)) continue;
                // He sees how fast it is losing HP, and knows how long his own blow takes to get there.
                double later = 0.55 + me.WindupTicks / 30.0 + Math.Max(0, Far(minion.Place, me.Position) - reach) / (me.SpeedMmPerSec / 1000.0)
                    + (me.Def.Basic.ProjectileSpeedMmPerSec > 0 ? Far(minion.Place, me.Position) * 1000 / me.Def.Basic.ProjectileSpeedMmPerSec : 0);
                double then = minion.Hp - LossOf(minion) * later;
                if (then > blow + JudgementHp * PersonProfile.Gauss(_random) || then < -2 * JudgementHp) continue;
                return me.Order == OrderKind.Attack && me.OrderTargetId == minion.Id ? null : Hit(minion);
            }
            bool isAlone = !look.Foes.Any(f => f.IsHero && Far(f.Place, me.Position) < 14);
            var gate = gates.Where(g => Far(g.Place, me.Position) < 14 && !isUnderFire(g.Place)).OrderBy(g => Far(g.Place, me.Position)).Select(g => (Seen?)g).FirstOrDefault();
            if (gate is Seen target && (isAlone || target.Share < 0.3)) return me.Order == OrderKind.Attack && me.OrderTargetId == target.Id ? null : Hit(target);
            if (isAlone && wave.Length > 0 && !isUnderFire(wave[0].Place))
            {
                var any = wave.OrderBy(m => m.Hp).First();
                if (Far(any.Place, me.Position) < 3 && !look.Me.Cast.HasValue && IsReady(me, AbilitySlot.Q, now)) return Cast(AbilitySlot.Q, () => Ahead(any.Id, 0));
                return me.Order == OrderKind.Attack ? null : Hit(any);
            }

            // Otherwise beside the own wave, a little behind its first minion. Without one, before the own gate.
            var own = look.Friends.Where(f => f.IsMinion && Math.Sign(f.Place.Y) == side).OrderByDescending(f => f.Place.X * out_).ToArray();
            Vec2 spot = own.Length > 0 && Far(own[0].Place, field.Fountain(me.Team)) > 14
                ? new Vec2(own[0].Place.X - (int)(out_ * (reach > 3 ? 4_000 : 1_800)), own[0].Place.Y + (int)(1_500 * PersonProfile.Gauss(_random)))
                : new Vec2((int)(-out_ * 38_000), side * 26_000);
            if (isUnderFire(spot)) spot = new Vec2(spot.X - (int)(out_ * 9_000), spot.Y);
            return Far(spot, me.Position) < 1.5 ? null : WalkTo(spot, me, now);
        }

        /// <summary>Players click again and again on the way, but not at every thought.</summary>
        private Intent? WalkTo(Vec2 to, HeroState me, int now)
        {
            if (now < _nextWalkClick && me.Order == OrderKind.Move) return null;
            _nextWalkClick = now + 12 + _random.Next(15);
            return Go(to);
        }

        private static Vec2 Toward(Vec2 from, Vec2 to, double metres)
        {
            double far = Math.Max(0.001, Far(from, to));
            return new Vec2(from.X + (int)((to.X - from.X) / far * metres), from.Y + (int)((to.Y - from.Y) / far * metres));
        }

        /// <summary>Along the own lane to the gate, and from there home.</summary>
        private static Vec2 Back(MatchField field, Team team, Vec2 place)
        {
            int left = team == Team.Blue ? -1 : 1;
            return place.X * left < 48_000 && Math.Abs(place.Y) > 15_000 ? new Vec2(left * 50_000, Math.Sign(place.Y) * 21_000) : field.Fountain(team);
        }
    }
}
