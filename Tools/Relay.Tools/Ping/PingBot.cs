#if DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// A player for the ping duels who can play any hero: everything he does follows from the numbers of the two heroes. Like
    /// <see cref="DuelBot"/>, he knows only what his client was told, and orders only what a person could.
    /// <para>He guards or dodges what he sees coming, uses his skills in their reach, runs once when he is badly hurt, and attacks
    /// in between. Attacks and skills he cannot answer in time he does not try to answer.</para>
    /// </summary>
    public sealed class PingBot
    {
        private const int NoticeMm = 14_000;
        private const int FarForUltimateMm = 10_000;
        private const int IdeaTicks = 4;        // how often he thinks of something new to do
        private const int AnswerTicks = 30;     // after this long without an answer to a button, he goes on
        private const int RepeatTicks = 90;     // an order lost on the way must not leave him standing for ever

        private readonly MatchClient _client;
        private readonly HeroDef _mine;
        private readonly HeroDef _theirs;
        private readonly RandomStream _random;
        private readonly List<CombatEventMessage> _fromOthers = new List<CombatEventMessage>();

        // By slot: the ticks on which spent charges are back, and the first tick on which trying makes sense.
        private readonly List<int>[] _back = Enumerable.Range(0, AbilitySlots.Count).Select(_ => new List<int>()).ToArray();
        private readonly int[] _notBefore = new int[AbilitySlots.Count];

        private int _now;                       // the newest tick he was told about
        private int _lockedUntil, _nextIdea, _awayUntil;
        private int _stopsHimUntil;
        private AbilitySlot? _asked;            // pressed, and no answer yet
        private int _askedAt;
        private Threat? _guarding, _dodging;    // what W or E is kept for
        private Threat? _behindArms; // what the arms are up for. When it has landed they come down
        private Vec2? _firstGoal, _lastSeen;
        private bool _hasRun, _hasMet;
        private int _attacking, _orderedAt = -RepeatTicks;

        /// <summary>
        /// The tick on which the server carries out what he orders now. His own hero is drawn that far ahead of all others, so he sees it, like a
        /// person who has got used to his ping. A guess from his own last buttons was 1 to 6 ticks too early, and his guards that much too late.
        /// </summary>
        private int Start => Math.Max(_now, (int)_client.Own!.Tick) + 1;

        /// <summary>One hit that is on its way.</summary>
        private sealed class Threat
        {
            public int CastId, SourceId, HitTick;
            public bool IsStraight;             // a step to the side is enough

            // Only for what flies. Until it leaves, both can come closer, so the time of the hit is worked out again and again.
            public int ReleaseTick, SpeedMmPerSec, FirstMm;
            public int SlideMm, SlideFrom, SlideTo; // he who shoots goes this far before, on these ticks
        }

        /// <param name="client">Nobody else may give its orders.</param>
        /// <param name="mine">The hero of this seat.</param>
        /// <param name="theirs">The hero of the only opponent.</param>
        /// <param name="seed">The same seed, seat and messages always give the same orders.</param>
        public PingBot(MatchClient client, HeroDef mine, HeroDef theirs, ulong seed)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _mine = mine ?? throw new ArgumentNullException(nameof(mine));
            _theirs = theirs ?? throw new ArgumentNullException(nameof(theirs));
            _random = new RandomStream(seed, $"ping-bot-{client.Seat}");
        }

        /// <summary>Tell him every event once, in order.</summary>
        public void Hear(CombatEventMessage e)
        {
            _now = Math.Max(_now, e.Tick + 1);
            if (e.SourceId == _client.HeroId)
            {
                if (e.Kind == SimEventKind.CastStarted) HasCast(e.Tick, (AbilitySlot)e.Amount);
                if (e.Kind == SimEventKind.CastCancelled) _lockedUntil = 0;
                if (e.Kind == SimEventKind.CastCancelled && e.Amount == (int)AbilitySlot.W) _behindArms = null;
                return;
            }
            _fromOthers.Add(e);
        }

        /// <summary>Tell him every refusal once. Only one button is ever unanswered, so a refused cast is that one.</summary>
        public void Hear(OrderRefusedMessage refused)
        {
            if (!(_asked is AbilitySlot slot)) return;
            switch (refused.Reason)
            {
                case OrderRefusal.NotReady: _notBefore[(int)slot] = _now + (slot == AbilitySlot.R ? 60 : 10); break;
                case OrderRefusal.NoMark:
                case OrderRefusal.NoTrail:
                case OrderRefusal.Busy: _notBefore[(int)slot] = _now + 3; break;
                case OrderRefusal.Disabled: _notBefore[(int)slot] = _now + 10; break;
                case OrderRefusal.NoAbility: _notBefore[(int)slot] = int.MaxValue; break;
                default: return;
            }
            _asked = null;
        }

        /// <summary>Call it when he has heard everything. It gives at most one order.</summary>
        public void Think()
        {
            if (_client.State.Newest is not SnapshotMessage view || view.Tick == 0 || _client.Status != ClientStatus.Playing) return;
            _now = Math.Max(_now, view.Tick);
            var me = view.Find(_client.HeroId)!.Value;
            foreach (var e in _fromOthers) See(view, me, e);
            _fromOthers.Clear();
            if (me.Hp == 0) return;
            if (_asked != null && _now - _askedAt > AnswerTicks) _asked = null;
            if (_asked != null) return;

            Watch(view, me, _guarding);
            Watch(view, me, _dodging);
            int start = Start;
            if (_guarding != null && start > _guarding.HitTick) _guarding = null;
            if (_dodging != null && start > _dodging.HitTick) _dodging = null;
            if (start < _lockedUntil) return;
            if (_behindArms != null)
            {
                Watch(view, me, _behindArms);
                if (_now <= _behindArms.HitTick) return;
                // Then he hits back, and that order takes the arms down.
                _behindArms = null;
                _orderedAt = -RepeatTicks;
            }
            if (_guarding is Threat hit)
            {
                // The middle of the window leaves room for a packet that is late. Arms that stay up need no timing (ruling R101).
                if (HoldsArms || start >= hit.HitTick - 3)
                {
                    _guarding = null;
                    if (HoldsArms) _behindArms = hit;
                    Press(AbilitySlot.W, WayTo(view, me, hit.SourceId) ?? default);
                    return;
                }
            }
            else if (_dodging is Threat dodged)
            {
                _dodging = null;
                Vec2 toSource = WayTo(view, me, dodged.SourceId) ?? me.Facing;
                Vec2 side = _random.Next(2) == 0 ? new Vec2(-toSource.Y, toSource.X) : new Vec2(toSource.Y, -toSource.X);
                if (!dodged.IsStraight) _awayUntil = _now + 25;
                Press(AbilitySlot.E, dodged.IsStraight ? side : -toSource);
                return;
            }

            if (NearestEnemy(view, me) is HeroSnapshot foe) Fight(view, me, foe);
            else Search(me);
        }

        private void Fight(SnapshotMessage view, HeroSnapshot me, HeroSnapshot foe)
        {
            _lastSeen = foe.Position;
            Vec2 way = foe.Position - me.Position;
            long distance = way.Length;
            if (distance <= NoticeMm || foe.Hp < foe.MaxHp || me.Hp < me.MaxHp) _hasMet = true;
            if (!_hasMet)
            {
                if (_now - _orderedAt >= RepeatTicks) FirstWalk(me);
                return;
            }

            if (!_hasRun && me.Hp * 10 < me.MaxHp * 3 && me.Hp < foe.Hp)
            {
                _hasRun = true;
                _awayUntil = _now + 45;
                if (CanStepAway && IsReady(AbilitySlot.E))
                {
                    Press(AbilitySlot.E, -way);
                    return;
                }
            }
            if (_now < _awayUntil)
            {
                if (_attacking != 0 || _now - _orderedAt > 15) Walk(me.Position - Longer(way, 6_000));
                return;
            }

            if (_guarding == null && _now >= _nextIdea)
            {
                _nextIdea = _now + IdeaTicks;
                if (HasIdea(me, foe, way, distance)) return;
            }
            // The server ends a chase when the target is out of sight, also when he is back before the next snapshot.
            bool isOver = _now - _orderedAt > Start - _now + 4 && view.Own!.Order != OrderKind.Attack;
            if (_attacking == foe.EntityId && !isOver && _now - _orderedAt < RepeatTicks) return;
            if (!_client.Attack(foe.EntityId)) return;
            _attacking = foe.EntityId;
            _orderedAt = _now;
        }

        private bool HasIdea(HeroSnapshot me, HeroSnapshot foe, Vec2 way, long distance)
        {
            if (_mine.R?.Shot is ShotDef big && IsReady(AbilitySlot.R) && distance <= FarForUltimateMm)
            {
                bool canFinish = DragonMath.Finishes(big, _mine, me, _theirs, foe);
                if ((canFinish || distance >= 3_000) && _random.Next(100) < (canFinish ? 70 : 20)) return Press(AbilitySlot.R, way);
            }
            foreach (var (slot, percent) in new[] { (AbilitySlot.R, 20), (AbilitySlot.E, 45) })
                if (_mine.Ability(slot)?.Area is AreaDef area && IsReady(slot) && distance <= area.RangeMm && Wants(slot, percent)) return Press(slot, way);
            if (_mine.R?.Echo != null && IsReady(AbilitySlot.R) && _client.State.Newest?.Own?.Trail != null && Wants(AbilitySlot.R, 40)) return Press(AbilitySlot.R, way);
            if (IsReady(AbilitySlot.Q) && distance <= ReachOfQ && Wants(AbilitySlot.Q, 35)) return Press(AbilitySlot.Q, way);
            if (!(_mine.E?.Dash is DashDef dash) || !IsReady(AbilitySlot.E)) return false;
            // A leap follows the one that is marked. Whether he is, the server knows.
            if (_mine.E.Leap.HasValue) return _client.State.Newest?.Own?.Mark != null && Wants(AbilitySlot.E, 45) && Press(AbilitySlot.E, way);
            // Three kinds of dash: into him, up to him when he is far, and away from him for those who shoot.
            if (dash.Hit.HasValue)
                return distance <= dash.DistanceMm + _mine.RadiusMm + _theirs.RadiusMm - 400 && Wants(AbilitySlot.E, 30) && Press(AbilitySlot.E, way);
            if (IsShooter) return distance < 3_500 && Wants(AbilitySlot.E, 45) && Press(AbilitySlot.E, -way);
            return distance > 3_000 && distance < 9_000 && Wants(AbilitySlot.E, 45) && Press(AbilitySlot.E, way);
        }

        private bool HoldsArms => _mine.W?.Guard?.IsHeld == true;
        private bool IsShooter => _mine.Basic.ProjectileSpeedMmPerSec > 0;
        private bool CanStepAway => _mine.E?.Dash is DashDef dash && !dash.Hit.HasValue && _mine.E.Leap == null;
        private long ReachOfQ => _mine.Q?.Strikes is StrikeDef strikes ? strikes.RangeMm - 400
            : _mine.Q?.Area is AreaDef area ? area.LengthMm + area.RangeMm - 1_000 : Math.Min(_mine.Q?.Shot?.RangeMm ?? 0, 8_000);

        private void See(SnapshotMessage view, HeroSnapshot me, CombatEventMessage e)
        {
            if (!(view.Find(e.SourceId) is HeroSnapshot source) || source.Team == me.Team) return;
            long distance = (source.Position - me.Position).Length;
            var hit = new Threat { CastId = e.CastId, SourceId = e.SourceId };
            if (e.Kind == SimEventKind.AttackStarted && e.TargetId == _client.HeroId)
            {
                hit.HitTick = hit.ReleaseTick = e.Tick + _theirs.Basic.WindupTicks;
                (hit.SpeedMmPerSec, hit.FirstMm) = (_theirs.Basic.ProjectileSpeedMmPerSec, _mine.RadiusMm);
                Aim(hit, distance, view.Tick);
                if (CanGuard(hit) && Wants(AbilitySlot.W, 35)) _guarding = hit;
            }
            if (e.Kind == SimEventKind.CastStarted && _theirs.Ability((AbilitySlot)e.Amount) is AbilityDef ability && SeeHit(ability, e.Tick, view.Tick, distance, hit))
            {
                if (CanGuard(hit) && Wants(AbilitySlot.W, 55)) _guarding = hit;
                else if (CanStepAway && IsReady(AbilitySlot.E) && Wants(AbilitySlot.E, 60)) _dodging = hit;
            }
            if (e.Kind != SimEventKind.AttackCancelled && e.Kind != SimEventKind.CastCancelled) return;
            if (_guarding?.CastId == e.CastId) _guarding = null;
            if (_dodging?.CastId == e.CastId) _dodging = null;
            if (_behindArms?.CastId == e.CastId) _behindArms = null;
        }

        /// <summary>When the hit of this ability that is most worth an answer comes. False when none can reach him.</summary>
        private bool SeeHit(AbilityDef ability, int start, int seen, long distance, Threat hit)
        {
            if ((ability.Finisher ?? ability.Strikes) is StrikeDef strike)
            {
                hit.HitTick = start + strike.FirstTick;
                return distance <= strike.RangeMm + 500;
            }
            if (ability.Shot is ShotDef shot)
            {
                hit.IsStraight = true;
                hit.ReleaseTick = start + shot.ReleaseTick;
                (hit.SpeedMmPerSec, hit.FirstMm) = (shot.SpeedMmPerSec, shot.WidthMm / 2 + _mine.RadiusMm);
                if (ability.Dash is DashDef slide) (hit.SlideMm, hit.SlideFrom, hit.SlideTo) = (slide.DistanceMm, start + slide.FirstTick, start + slide.FirstTick + slide.Ticks);
                Aim(hit, distance, seen);
                return distance <= shot.RangeMm + 2_000;
            }
            if (!(ability.Dash is DashDef dash) || !dash.Hit.HasValue) return false;
            long gap = Math.Max(0, distance - _mine.RadiusMm - _theirs.RadiusMm);
            hit.IsStraight = true;
            // By the time he notices, the other one is often on his way already, and only the rest of it is still to come.
            hit.HitTick = Math.Max(start + dash.FirstTick, seen) + (int)(gap * dash.Ticks / dash.DistanceMm);
            return gap <= dash.DistanceMm;
        }

        private static void Watch(SnapshotMessage view, HeroSnapshot me, Threat? hit)
        {
            if (hit != null && view.Tick <= hit.ReleaseTick && WayTo(view, me, hit.SourceId) is Vec2 way) Aim(hit, way.Length, view.Tick);
        }

        /// <summary>When a shot hits that leaves from where its owner will be then. Nothing changes for a hit that does not fly.</summary>
        private static void Aim(Threat hit, long distance, int seen)
        {
            if (hit.SpeedMmPerSec == 0) return;
            long slide = hit.SlideMm == 0 ? 0 : (long)hit.SlideMm * Math.Clamp(hit.SlideTo - seen, 0, hit.SlideTo - hit.SlideFrom) / (hit.SlideTo - hit.SlideFrom);
            hit.HitTick = hit.ReleaseTick + (int)(Math.Max(0, distance - slide - hit.FirstMm) * Simulation.TicksPerSecond / hit.SpeedMmPerSec);
        }

        // Twice as likely the first time, so that even a short duel shows every button.
        private bool Wants(AbilitySlot slot, int percent) => _random.Next(100) < (_back[(int)slot].Count == 0 ? 2 * percent : percent);

        private bool CanGuard(Threat hit) =>
            _guarding == null && _behindArms == null && _asked == null && IsReady(AbilitySlot.W) && hit.HitTick > _stopsHimUntil && _lockedUntil < hit.HitTick - 1 && Start <= hit.HitTick;

        private bool IsReady(AbilitySlot slot)
        {
            int start = Start;
            return _mine.Ability(slot) is AbilityDef ability && start >= _notBefore[(int)slot] && _back[(int)slot].Count(b => b > start) < ability.Charges;
        }

        private void HasCast(int tick, AbilitySlot slot)
        {
            AbilityDef ability = _mine.Ability(slot)!;
            var back = _back[(int)slot];
            back.Add(Math.Max(tick, back.Count == 0 ? 0 : back[^1]) + ability.CooldownTicks);
            _notBefore[(int)slot] = tick + ability.TicksBetweenCasts;
            // What she has drawn is about to stop his blow, so there will be nothing to block.
            if (ability.Area is AreaDef area && area.Damage > 0 && area.Status.HasValue) _stopsHimUntil = tick + area.LastTick + area.Status.Value.Ticks;
            _lockedUntil = slot == AbilitySlot.W && HoldsArms ? tick : tick + ability.ControlTick; // behind his arms he can do anything
            if (_asked == slot) _asked = null;
        }

        private bool Press(AbilitySlot slot, Vec2 aim)
        {
            if (!_client.Cast(slot, aim)) return false;
            _asked = slot;
            _askedAt = _now;
            return true;
        }

        // Nobody in sight: first to where the enemy was last, then to the middle, where sooner or later everybody comes.
        private void Search(HeroSnapshot me)
        {
            if (_lastSeen is Vec2 place && (place - me.Position).LengthSquared < 1_000_000L)
            {
                _lastSeen = null;
                _orderedAt = -RepeatTicks;
            }
            if (_attacking == 0 && _now - _orderedAt < RepeatTicks) return;
            if (_lastSeen.HasValue) Walk(_lastSeen.Value);
            else FirstWalk(me);
        }

        // Somewhere on his own side of the middle, so that no two duels begin the same.
        private void FirstWalk(HeroSnapshot me)
        {
            _firstGoal ??= new Vec2((me.Team == Team.Blue ? -1 : 1) * (1_000 + _random.Next(2_000)), _random.Next(10_001) - 5_000);
            Walk(_firstGoal.Value);
        }

        private void Walk(Vec2 to)
        {
            to = new Vec2(Math.Clamp(to.X, -Crossroads.HalfWidthMm, Crossroads.HalfWidthMm), Math.Clamp(to.Y, -Crossroads.HalfHeightMm, Crossroads.HalfHeightMm));
            if (!_client.Move(to)) return;
            _attacking = 0;
            _orderedAt = _now;
        }

        private static Vec2? WayTo(SnapshotMessage view, HeroSnapshot me, int id) => view.Find(id) is HeroSnapshot other ? other.Position - me.Position : (Vec2?)null;

        private static Vec2 Longer(Vec2 way, int mm) => Direction.TryFrom(way, out var direction) ? direction.Offset(mm) : new Vec2(mm, 0);

        private static HeroSnapshot? NearestEnemy(SnapshotMessage view, HeroSnapshot me)
        {
            HeroSnapshot? nearest = null;
            long best = long.MaxValue;
            foreach (var hero in view.Heroes)
            {
                long far = (hero.Position - me.Position).LengthSquared;
                if (hero.Team == me.Team || hero.Hp == 0 || far >= best) continue;
                nearest = hero;
                best = far;
            }
            return nearest;
        }
    }
}
#endif
