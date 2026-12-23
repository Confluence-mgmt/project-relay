#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// A player for test duels that uses every button. It knows only what its client was told and what every player can read
    /// about Jinwoo, and it orders only what a person could, through the same client. Its choices are random numbers from the
    /// seed, so the same messages always give the same fight.
    /// <para>It guards or dodges what it sees coming, throws Dragon Kick from some way off, dashes in, punches in reach, and
    /// runs once when it is badly hurt. In between its hero attacks by itself.</para>
    /// </summary>
    public sealed class LabBot
    {
        // The ability page. Practice and real kit differ only in when R unlocks, and that the server says by refusing it.
        private static readonly HeroDef Kit = JinwooKit.Hero;

        private const int FirstWalkMm = 5_000;  // how far from the middle it goes first, at most
        private const int NoticeMm = 14_000;
        private const int NearForKickMm = 3_000, FarForKickMm = 10_000;
        private const int DashOverMm = 3_000, DashUpToMm = 9_000;
        private const int IdeaTicks = 4;        // how often it thinks of something new to do
        private const int AnswerTicks = 30;     // after this long without an answer to a button, it goes on
        private const int RepeatTicks = 90;     // an order lost on the way must not leave it standing for ever

        private readonly MatchClient _client;
        private readonly RandomStream _random;

        // Looked at when it has heard everything of a tick. Otherwise the side whose events come first would play better.
        private readonly List<CombatEventMessage> _fromOthers = new List<CombatEventMessage>();

        // By slot: the ticks on which spent charges are back, and the first tick on which trying makes sense.
        private readonly List<int>[] _back = Enumerable.Range(0, AbilitySlots.Count).Select(_ => new List<int>()).ToArray();
        private readonly int[] _notBefore = new int[AbilitySlots.Count];

        private int _now;                       // the newest tick it was told about
        private int _lag = 2;                   // how many ticks later than that an order starts. Measured with every button
        private int _lockedUntil, _nextIdea;
        private AbilitySlot? _asked;            // pressed, and no answer yet
        private int _askedAt;
        private Threat? _guarding, _dodging;    // what W or E is kept for
        private Vec2? _firstGoal;
        private int _awayUntil;
        private bool _hasRun, _hasMet;
        private Vec2? _lastSeen;                // where an enemy was when it last saw one, until it has looked there
        private int _attacking, _orderedAt = -RepeatTicks; // the target of the standing order, 0 for a walk

        private sealed class Threat
        {
            public int CastId, SourceId, HitTick;
            public bool IsKick;
        }

        public LabBot(MatchClient client, ulong seed)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _random = new RandomStream(seed, $"duel-bot-{client.Seat}");
        }

        /// <summary>Tell it every event once, in order.</summary>
        public void Hear(CombatEventMessage e)
        {
            _now = Math.Max(_now, e.Tick + 1);
            if (e.SourceId == _client.HeroId)
            {
                if (e.Kind == SimEventKind.CastStarted) HasCast(e.Tick, (AbilitySlot)e.Amount);
                if (e.Kind == SimEventKind.CastCancelled) _lockedUntil = 0;
            }
            else
            {
                _fromOthers.Add(e);
            }
        }

        private void See(SnapshotMessage view, CombatEventMessage e)
        {
            // Nothing is known of someone it does not see, nor of one who has just gone out of sight.
            if (!(view.Find(e.SourceId) is HeroSnapshot source) || source.Team == Me(view).Team) return;
            if (e.Kind == SimEventKind.AttackStarted && e.TargetId == _client.HeroId) SeeAttack(e);
            if (e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.Q) SeeFists(WayTo(view, source), e);
            if (e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.R) SeeKick(WayTo(view, source), e);
            if (e.Kind == SimEventKind.CastReleased && e.Amount == (int)AbilitySlot.R && _guarding?.CastId == e.CastId)
                _guarding.HitTick = e.Tick + FlightTicks((source.Position - Me(view).Position).Length);
            if (e.Kind == SimEventKind.AttackCancelled || e.Kind == SimEventKind.CastCancelled)
            {
                if (_guarding?.CastId == e.CastId) _guarding = null;
                if (_dodging?.CastId == e.CastId) _dodging = null;
            }
        }

        /// <summary>Tell it every refusal once. Only one button is ever unanswered, so a refused cast is that one.</summary>
        public void Hear(OrderRefusedMessage refused)
        {
            if (!(_asked is AbilitySlot slot)) return;
            switch (refused.Reason)
            {
                case OrderRefusal.NotReady: _notBefore[(int)slot] = _now + (slot == AbilitySlot.R ? 60 : 10); break;
                case OrderRefusal.Busy: _notBefore[(int)slot] = _now + 3; break;
                case OrderRefusal.Disabled: _notBefore[(int)slot] = _now + 10; break;
                case OrderRefusal.NoAbility: _notBefore[(int)slot] = int.MaxValue; break;
                default: return;
            }
            _asked = null;
        }

        /// <summary>Call it after every update of the client, when it has heard everything. It gives at most one order.</summary>
        public void Think()
        {
            // Orders from before the first tick are mostly thrown away.
            if (_client.State.Newest is not SnapshotMessage view || view.Tick == 0 || _client.Status != ClientStatus.Playing) return;
            _now = Math.Max(_now, view.Tick);
            foreach (var e in _fromOthers) See(view, e);
            _fromOthers.Clear();
            var me = Me(view);
            if (me.Hp == 0) return;
            if (_asked != null && _now - _askedAt > AnswerTicks) _asked = null;
            if (_asked != null) return;

            int start = _now + _lag;
            if (_guarding != null && start > _guarding.HitTick) { _guarding = null; _guardAt = 0; }
            if (_dodging != null && start > _dodging.HitTick) _dodging = null;
            if (start < _lockedUntil) return;

            if (_idea is var (slot0, aim0) && _now - _ideaAt >= Math.Max(IdeaWait, IdeaHold))
            {
                _idea = null;
                if ((IdeaWait > 0 || (_guarding == null && _dodging == null)) && IsReady(slot0)) { Press(slot0, aim0); return; }
            }
            if (_guarding is Threat hit)
            {
                // The window is six ticks. Aiming for its middle leaves room for a packet that is late.
                if (start >= hit.HitTick - Lead - (Wobble > 0 ? (hit.CastId * 7 + _client.Seat) % (Wobble + 1) - Wobble / 2 : 0))
                {
                    if (GuardWait > 0 && _guardAt == 0) { _guardAt = _now + GuardWait; }
                    if (GuardWait > 0 && _now < _guardAt) return;
                    _guardAt = 0;
                    _guarding = null;
                    // Without a direction it guards where it looks.
                    Press(AbilitySlot.W, view.Find(hit.SourceId) is HeroSnapshot striker ? WayTo(view, striker) : default);
                    return;
                }
            }
            else if (_dodging is Threat dodged)
            {
                _dodging = null;
                Vec2 toSource = view.Find(dodged.SourceId) is HeroSnapshot source ? WayTo(view, source) : new Vec2(me.Facing.X, me.Facing.Y);
                // Out of the way of a dragon, and away from fists.
                Vec2 side = _random.Next(2) == 0 ? new Vec2(-toSource.Y, toSource.X) : new Vec2(toSource.Y, -toSource.X);
                if (!dodged.IsKick) _awayUntil = _now + 25;
                Press(AbilitySlot.E, dodged.IsKick ? side : -toSource);
                return;
            }

            if (NearestEnemy(view, me) is not HeroSnapshot foe)
            {
                Search(me);
                return;
            }
            _lastSeen = foe.Position;
            Vec2 way = foe.Position - me.Position;
            long distance = way.Length;
            if (distance <= NoticeMm || foe.Hp < foe.MaxHp || me.Hp < me.MaxHp) _hasMet = true;
            if (!_hasMet)
            {
                if (_now - _orderedAt >= RepeatTicks) FirstWalk(me);
                return;
            }

            if (!Off.Contains("r") && !_hasRun && me.Hp * 10 < me.MaxHp * 3 && me.Hp < foe.Hp)
            {
                _hasRun = true;
                _awayUntil = _now + 45;
                if (IsReady(AbilitySlot.E))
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
                _nextIdea = _now + (Every == EveryTo ? Every : (_pace ??= new Random(_client.Seat * 31 + _now)).Next(Every, EveryTo + 1));
                if (IdeaWait == 0 && IdeaHold == 0) { if (HasIdea(foe, way, distance)) return; }
                else
                {
                    _dry = true; _idea = null;
                    HasIdea(foe, way, distance);
                    _dry = false;
                    if (_idea != null) { _ideaAt = _now; _nextIdea = _now + Math.Max(IdeaWait, IdeaHold) + 1; }
                }
            }
            // The server ends a chase when the target is out of sight, also when he is back before the next snapshot.
            bool isOver = _now - _orderedAt > _lag + 4 && view.Own!.Order != OrderKind.Attack;
            if (_attacking != foe.EntityId || isOver || _now - _orderedAt >= RepeatTicks)
            {
                if (!_client.Attack(foe.EntityId)) return;
                _attacking = foe.EntityId;
                _orderedAt = _now;
            }
        }

        private bool HasIdea(HeroSnapshot foe, Vec2 way, long distance)
        {
            bool canFinish = foe.Hp < Kit.R!.Shot!.Value.Damage + foe.MaxHp * 15 / 100;
            if (!Off.Contains("R") && IsReady(AbilitySlot.R) && distance <= FarForKickMm && (canFinish || distance >= NearForKickMm) && _random.Next(100) < (canFinish ? 70 : 20))
                return Press(AbilitySlot.R, way);
            if (!Off.Contains("Q") && IsReady(AbilitySlot.Q) && distance <= Kit.Q!.Strikes!.Value.RangeMm - 400 && Wants(AbilitySlot.Q, 35))
                return Press(AbilitySlot.Q, way);
            // Not when it is close: the dash would only shove the other one along.
            if (!Off.Contains("E") && IsReady(AbilitySlot.E) && distance > DashOverMm && distance < DashUpToMm && Wants(AbilitySlot.E, 45))
                return Press(AbilitySlot.E, way);
            return false;
        }

        private void SeeAttack(CombatEventMessage e)
        {
            var hit = new Threat { CastId = e.CastId, SourceId = e.SourceId, HitTick = e.Tick + Kit.Basic.WindupTicks };
            if (!Off.Contains("b") && CanGuard(hit) && Wants(AbilitySlot.W, 35)) _guarding = hit;
        }

        private void SeeFists(Vec2 way, CombatEventMessage e)
        {
            if (way.Length > Kit.Q!.Finisher!.Value.RangeMm + 500) return;
            var cross = new Threat { CastId = e.CastId, SourceId = e.SourceId, HitTick = e.Tick + Kit.Q.Finisher.Value.FirstTick };
            // The cross gives the most back. It takes the four before it for that.
            if (!Off.Contains("c") && CanGuard(cross) && Wants(AbilitySlot.W, 55)) _guarding = cross;
            else if (!Off.Contains("d") && IsReady(AbilitySlot.E) && Wants(AbilitySlot.E, 60)) _dodging = cross;
        }

        private void SeeKick(Vec2 way, CombatEventMessage e)
        {
            ShotDef dragon = Kit.R!.Shot!.Value;
            long distance = way.Length;
            if (distance > dragon.RangeMm + 2_000) return;
            // It slides nearer before it fires. When it does, the release says exactly from where.
            long slide = Math.Min(distance, Kit.R.Dash!.Value.DistanceMm);
            var hit = new Threat { CastId = e.CastId, SourceId = e.SourceId, IsKick = true, HitTick = e.Tick + dragon.ReleaseTick + FlightTicks(distance - slide) };
            if (!Off.Contains("k") && CanGuard(hit) && Wants(AbilitySlot.W, 60)) _guarding = hit;
            else if (!Off.Contains("d") && IsReady(AbilitySlot.E) && Wants(AbilitySlot.E, 60)) _dodging = hit;
        }

        // Twice as likely the first time, so that even a short duel shows every button.
        private bool Wants(AbilitySlot slot, int percent) => _random.Next(100) < (_back[(int)slot].Count == 0 ? 2 * percent : percent);

        private bool CanGuard(Threat hit) =>
            _guarding == null && _asked == null && IsReady(AbilitySlot.W) && _lockedUntil < hit.HitTick - 1 && _now + _lag <= hit.HitTick;

        // From the release until the dragon's front touches the hero.
        private static int FlightTicks(long distance)
        {
            ShotDef dragon = Kit.R!.Shot!.Value;
            long gap = Math.Max(0, distance - dragon.WidthMm / 2 - Kit.RadiusMm);
            return (int)(gap * Simulation.TicksPerSecond / dragon.SpeedMmPerSec);
        }

        private bool IsReady(AbilitySlot slot)
        {
            int start = _now + _lag;
            return start >= _notBefore[(int)slot] && _back[(int)slot].Count(b => b > start) < Kit.Ability(slot)!.Charges;
        }

        private void HasCast(int tick, AbilitySlot slot)
        {
            AbilityDef ability = Kit.Ability(slot)!;
            var back = _back[(int)slot];
            // One charge after another.
            back.Add(Math.Max(tick, back.Count == 0 ? 0 : back[^1]) + ability.CooldownTicks);
            _notBefore[(int)slot] = tick + ability.TicksBetweenCasts;
            _lockedUntil = tick + ability.ControlTick;
            if (_asked != slot) return;
            _asked = null;
            _lag = Math.Clamp(tick - _askedAt, 0, 15);
        }

        public static string Off = ""; public static int Lead = int.Parse(Environment.GetEnvironmentVariable("LEAD") ?? "3"), Wobble = int.Parse(Environment.GetEnvironmentVariable("WOB") ?? "0");
        private int _guardAt; public int GuardWait, IdeaWait, IdeaHold, Every = 4, EveryTo = 4;
        private Random? _pace;
        private bool _dry;
        private (AbilitySlot, Vec2)? _idea;
        private int _ideaAt;
        public int[] Dodges = new int[4];
        private bool Press(AbilitySlot slot, Vec2 aim)
        {
            if (_dry) { _idea = (slot, aim); return true; }
            if (!_client.Cast(slot, aim)) return false;
            _asked = slot;
            _askedAt = _now;
            return true;
        }

        // Nobody in sight: first to where an enemy last was, then to the middle, where sooner or later everybody comes.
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

        // Somewhere on its own side of the middle, so no two duels begin the same.
        private void FirstWalk(HeroSnapshot me)
        {
            _firstGoal ??= new Vec2((me.Team == Team.Blue ? -1 : 1) * (1_000 + _random.Next(2_000)), _random.Next(2 * FirstWalkMm + 1) - FirstWalkMm);
            Walk(_firstGoal.Value);
        }

        private void Walk(Vec2 to)
        {
            to = new Vec2(Math.Clamp(to.X, -Crossroads.HalfWidthMm, Crossroads.HalfWidthMm), Math.Clamp(to.Y, -Crossroads.HalfHeightMm, Crossroads.HalfHeightMm));
            if (!_client.Move(to)) return;
            _attacking = 0;
            _orderedAt = _now;
        }

        private HeroSnapshot Me(SnapshotMessage view) => view.Find(_client.HeroId)!.Value;

        private Vec2 WayTo(SnapshotMessage view, HeroSnapshot other) => other.Position - Me(view).Position;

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
