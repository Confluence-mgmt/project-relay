using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Everything Jinwoo is seen doing in the match, before anything is drawn: which move of which hero, and which fire. It is made from
    /// <see cref="CastBook"/> and the server's events.
    /// <para>What begins with a move, begins with the cast, for the own hero at once. That something hit, was blocked or stunned is only ever
    /// told by the server, and only <see cref="Hear"/> starts pictures of it (docs/MUST-HOLD.md, line 2).</para>
    /// </summary>
    public sealed class HeroStage
    {
        /// <summary>The server does not say how long somebody else is stunned. This is the shortest stun of the game, so nobody is shown stunned who is not.</summary>
        public const int ShortestStun = 15;

        private const int MostShows = 96, MostNotes = 64;
        private const float BlockPause = 1.5f;

        /// <summary>One set of rows of the timing table that is playing.</summary>
        internal struct Show
        {
            public EffectRow[] Rows;
            public double Heard;       // for a hit: the server's tick
            public HeroActor Of;       // whose clock and place it has. Null for a hit
            public Act Act;
            public int Serial;         // of that act
            public int Rides;          // for a hit: whom it is on
            public MapPoint Facing, Place;
            public float Height, Metres;
            public int Seed;

            /// <summary>Its tick 0. That of a move goes along when its place in it becomes clearer.</summary>
            public double Start => Act?.Start ?? Heard;
        }

        private struct Note
        {
            public int CastId, Start, LastRelease, Gap;
            public AbilitySlot? Slot;  // null for a basic attack
        }

        private readonly HeroActor[] actors = new HeroActor[WorldState.SeatCount];
        private readonly BodyPose scratch;
        private readonly Show[] shows = new Show[MostShows];
        private readonly Note[] notes = new Note[MostNotes];
        private readonly double[] stunnedUntil = new double[WorldState.SeatCount]; // on the server's clock
        private readonly List<CombatEventMessage> heard = new List<CombatEventMessage>();
        private int nextNote, lastHitCast, lastHitTick, lastHitTarget;
        private bool isOver;
        private IReadOnlyList<HeroPose> heroes = Array.Empty<HeroPose>();
        private IReadOnlyList<UnitPose> units = Array.Empty<UnitPose>();

        /// <param name="body">His body.</param>
        /// <param name="moves">His moves.</param>
        /// <param name="isHis">For each seat whether Jinwoo sits there. The others keep their stand-in.</param>
        public HeroStage(HeroBody body, JinwooMoves moves, Func<int, bool> isHis)
        {
            Moves = moves;
            scratch = new BodyPose(body.Names.Length);
            for (int seat = 0; seat < actors.Length; seat++)
                if (isHis(seat)) actors[seat] = new HeroActor(body, moves);
            Forget();
        }

        public JinwooMoves Moves { get; }
        public double Now { get; private set; }

        internal Show[] Shows => shows;

        /// <summary>Null when this hero has no body of his own.</summary>
        public HeroActor Actor(int entityId) => EntityIds.IsHero(entityId) ? actors[entityId - EntityIds.FirstHero] : null;

        public bool Has(int entityId) => Actor(entityId) != null;

        /// <summary>Whether he is shown stunned now.</summary>
        public bool IsStunned(int entityId) => EntityIds.IsHero(entityId) && Now < stunnedUntil[entityId - EntityIds.FirstHero];

        /// <summary>How many sets of rows play now. For tests.</summary>
        public int CountOf(EffectRow[] rows)
        {
            int count = 0;
            foreach (Show show in shows) count += show.Rows == rows ? 1 : 0;
            return count;
        }

        /// <summary>Another match.</summary>
        public void Forget()
        {
            for (int seat = 0; seat < actors.Length; seat++)
            {
                actors[seat]?.Forget(EntityIds.FirstHero + seat);
                stunnedUntil[seat] = -1;
            }
            Array.Clear(shows, 0, shows.Length);
            Array.Clear(notes, 0, notes.Length);
            heard.Clear();
            lastHitCast = lastHitTick = lastHitTarget = 0;
            isOver = false;
        }

        // ---- the server's word ---------------------------------------------------------------------------------------------------

        /// <summary>Tell it every event once, in order, before <see cref="Follow"/>. What it says is shown when everybody has his place.</summary>
        public void Hear(CombatEventMessage e) => heard.Add(e);

        private void Tell(CombatEventMessage e)
        {
            switch (e.Kind)
            {
                case SimEventKind.AttackStarted:
                    Know(e.CastId, null, e.Tick);
                    break;
                case SimEventKind.CastStarted:
                    Know(e.CastId, (AbilitySlot)e.Amount, e.Tick);
                    break;
                case SimEventKind.CastReleased:
                    ref Note note = ref Know(e.CastId, (AbilitySlot)e.Amount, -1);
                    if (note.LastRelease != e.Tick)
                    {
                        note.Gap = note.LastRelease > 0 ? e.Tick - note.LastRelease : 0;
                        note.LastRelease = e.Tick;
                    }
                    break;
                case SimEventKind.Damage:
                case SimEventKind.ShieldDamaged:
                case SimEventKind.Executed:
                    Hit(e);
                    break;
                case SimEventKind.Blocked:
                    Block(e);
                    break;
                case SimEventKind.StatusApplied:
                    if ((StatusKind)e.Amount == StatusKind.Stun) Stun(e.TargetId, e.Tick, e.Tick + ShortestStun);
                    break;
            }
        }

        private ref Note Know(int castId, AbilitySlot? slot, int start)
        {
            for (int i = 0; i < notes.Length; i++)
                if (notes[i].CastId == castId) return ref notes[i];
            nextNote = (nextNote + 1) % notes.Length;
            notes[nextNote] = new Note { CastId = castId, Slot = slot, Start = start };
            return ref notes[nextNote];
        }

        // A hit on somebody by a blow or a dragon of Jinwoo's.
        private void Hit(CombatEventMessage e)
        {
            // One blow can break a shield, take HP and finish somebody off. It is one hit.
            if (e.CastId == lastHitCast && e.Tick == lastHitTick && e.TargetId == lastHitTarget) return;
            HeroActor by = Actor(e.SourceId);
            if (by == null) return;
            Note? known = null;
            foreach (Note note in notes)
                if (note.CastId == e.CastId && note.CastId != 0) known = note;
            Act act = by.IsShown ? by.Of(e.CastId) : null;
            AbilitySlot? slot = known?.Slot;
            if (known == null && act != null && act.Move == Move.Q) slot = AbilitySlot.Q;
            (lastHitCast, lastHitTick, lastHitTarget) = (e.CastId, e.Tick, e.TargetId);

            bool isCross = slot == AbilitySlot.Q && known is Note q && (q.Start >= 0 ? e.Tick - q.Start > 40 : q.Gap > 12);
            bool isHeavy = isCross || slot == AbilitySlot.R;
            EffectRow[] rows = slot == null ? JinwooEffects.BasicHit : slot == AbilitySlot.R ? JinwooEffects.RHit : isCross ? JinwooEffects.QHeavy : JinwooEffects.QHit;
            MapPoint facing = by.Facing;
            float height = 1.15f;
            // The own attack runs under a number of its own until the server names it. It is the newest one of its kind.
            if (by.IsShown && slot != AbilitySlot.R)
            {
                act ??= NewestOf(by, slot);
                if (act != null)
                {
                    var (tick, isRight) = Blow(act, isCross, e.Tick, known);
                    facing = act.Facing;
                    height = by.Fist(isRight, act.Start + tick, scratch).y;
                    by.Pause(act, tick, isHeavy ? JinwooEffects.LookPauseHeavy : JinwooEffects.LookPauseLight);
                }
            }
            if (!TryPlace(e.TargetId, out MapPoint place)) return;
            if (slot == AbilitySlot.R && by.IsShown && (place - by.Pose.Position).Length > 0.1f) facing = (place - by.Pose.Position).Normalized();
            Actor(e.TargetId)?.Flinch(Actor(e.TargetId).FromServer(e.Tick), isHeavy, facing);
            Play(new Show { Rows = rows, Heard = e.Tick, Rides = e.TargetId, Facing = facing, Place = place, Height = height, Seed = e.CastId * 7 + e.Tick });
        }

        private static Act NewestOf(HeroActor by, AbilitySlot? slot)
        {
            for (int age = 0; age < HeroActor.RecentCount; age++)
            {
                Act act = by.Recent(age);
                if (act != null && (slot == null ? JinwooMoves.IsBasic(act.Move) : slot == AbilitySlot.Q && act.Move == Move.Q)) return act;
            }
            return null;
        }

        // Which blow of the move it was.
        private (float Tick, bool IsRight) Blow(Act act, bool isCross, int tick, Note? known)
        {
            IReadOnlyList<(float Tick, bool IsRight)> hits = Moves.Clip(act.Move).Hits;
            if (hits.Count == 1) return hits[0];
            if (isCross) return hits[hits.Count - 1];
            double at = known is Note note && note.Start >= 0 ? tick - note.Start : act.LandsOn;
            var best = hits[0];
            for (int i = 0; i + 1 < hits.Count; i++)
                if (Math.Abs(hits[i].Tick - at) < Math.Abs(best.Tick - at)) best = hits[i];
            return best;
        }

        private void Block(CombatEventMessage e)
        {
            HeroActor actor = Actor(e.TargetId);
            if (actor == null || !actor.IsShown || !actor.Pose.IsAlive) return;
            double start = actor.FromServer(e.Tick);
            Act guard = actor.Newest;
            // Two blows in one guard: the first one opens the arms, both add to the power.
            if (guard != null && guard.Move == Move.Block && start < guard.Start + CastBook.Kit.W.Guard.Value.WindowTicks) return;
            MapPoint facing = guard != null && guard.Move == Move.W ? guard.Facing : actor.Pose.Facing;
            Act act = actor.Begin(Move.Block, start, facing);
            actor.GainPower(start);
            actor.Pause(act, 0, BlockPause);
            Play(actor, act, JinwooEffects.WBlock);
        }

        /// <summary>He is stunned, says the server.</summary>
        private void Stun(int heroId, double from, double until)
        {
            if (!EntityIds.IsHero(heroId)) return;
            ref double end = ref stunnedUntil[heroId - EntityIds.FirstHero];
            end = Math.Max(end, until);
            HeroActor actor = Actor(heroId);
            if (actor == null || !actor.IsShown || !actor.Pose.IsAlive) return;
            Act act = actor.Newest;
            if (act == null || act.Move != Move.Stun || actor.Time >= act.End) act = actor.Begin(Move.Stun, actor.FromServer(from), actor.Pose.Facing);
            act.End = actor.FromServer(end);
        }

        // ---- every frame -----------------------------------------------------------------------------------------------------------

        /// <summary>Call it every frame after the events: everybody goes to his place, what he began begins, and then the server's word is shown.</summary>
        /// <param name="shown">How far behind <paramref name="now"/> the places of the others are, in ticks.</param>
        public void Follow(IReadOnlyList<HeroPose> poses, IReadOnlyList<UnitPose> shownUnits, CastBook casts, double now, double shown)
        {
            heroes = poses;
            units = shownUnits;
            Now = now;
            for (int seat = 0; seat < actors.Length; seat++)
            {
                HeroActor actor = actors[seat];
                if (actor == null) continue;
                int id = EntityIds.FirstHero + seat;
                if (!Interpolation.TryFind(poses, id, out HeroPose pose))
                {
                    if (actor.IsShown) Hide(actor);
                    continue;
                }
                double before = actor.Time;
                bool isNew = !actor.IsShown;
                actor.Stand(pose, casts.TimeOf(id, now), now);
                double passed = isNew ? 0 : Math.Max(0, actor.Time - before);
                if (pose.IsAlive) ReadMoves(actor, casts, now, now - shown, passed);
                else stunnedUntil[seat] = -1;
            }
            foreach (CombatEventMessage e in heard) Tell(e);
            heard.Clear();
            foreach (HeroActor actor in actors)
                if (actor != null && actor.IsShown) actor.Finish();
        }

        // Nothing of him is left in the fog, not even his dust. What he already did to somebody in sight stays.
        private void Hide(HeroActor actor)
        {
            for (int i = 0; i < shows.Length; i++)
                if (shows[i].Of == actor) shows[i] = default;
            stunnedUntil[actor.EntityId - EntityIds.FirstHero] = -1;
            actor.Forget(actor.EntityId);
        }

        private void ReadMoves(HeroActor actor, CastBook casts, double now, double behind, double passed)
        {
            int id = actor.EntityId;
            for (int i = 0; i < casts.Casts.Count; i++)
            {
                CastShow cast = casts.Casts[i];
                if (cast.SourceId != id) continue;
                double time = casts.TimeOf(cast, now);
                Act act = actor.Of(cast.CastId);
                if (act == null)
                {
                    double start = actor.Time - (time - cast.StartTick);
                    // The others are drawn a little in the past, and the way he dashes with them.
                    double later = cast.Slot == AbilitySlot.E && !cast.IsOwn ? behind : 0;
                    Move move = cast.Slot == AbilitySlot.Q ? Move.Q : cast.Slot == AbilitySlot.W ? Move.W : cast.Slot == AbilitySlot.E ? Move.E : Move.R;
                    act = actor.Begin(move, start + later, cast.Facing, cast.CastId);
                    act.KnownFor = cast.IsPart || move == Move.W ? 0 : cast.EndTick - cast.StartTick - later - 1;
                    Play(actor, act, move == Move.Q ? JinwooEffects.Q : move == Move.W ? JinwooEffects.W : move == Move.E ? JinwooEffects.E : JinwooEffects.R);
                }
                act.IsFollowed = true;
                act.Facing = cast.Facing;
                if (cast.IsPart) FindPlace(actor, act, cast, time);
            }
            for (int i = 0; i < casts.Windups.Count; i++)
            {
                WindupShow windup = casts.Windups[i];
                if (windup.SourceId != id) continue;
                Act act = actor.Of(windup.CastId);
                if (act == null)
                {
                    // His blow lands with the rules' own tick, wherever the windup was longer or shorter.
                    double start = actor.Time - (casts.TimeOf(id, now) - (windup.ReleaseTick - JinwooMoves.BasicHit));
                    act = actor.BeginBasic(start, actor.Pose.Facing, windup.CastId, windup.TargetId);
                    act.KnownFor = JinwooMoves.BasicHit - 0.5;
                    Play(actor, act, act.Move == Move.BasicRight ? JinwooEffects.BasicR : JinwooEffects.BasicL);
                }
                act.IsFollowed = true;
                act.ReleaseTick = windup.ReleaseTick;
            }
            for (int i = 0; i < casts.Shots.Count; i++)
            {
                ShotShow shot = casts.Shots[i];
                // He came into sight in the middle of the kick: the dragon says on which tick he is.
                if (shot.SourceId != id || actor.Of(shot.CastId) != null || NewestIs(actor, Move.R)) continue;
                double start = actor.Time - (now - shot.StartTick) - JinwooMoves.DragonLeaves;
                Play(actor, actor.Begin(Move.R, start, shot.Facing, shot.CastId), JinwooEffects.R);
            }

            for (int age = 0; age < HeroActor.RecentCount; age++)
            {
                Act act = actor.Recent(age);
                if (act == null || actor.Time >= act.End) continue;
                // Gone before it could be over: he called it off, was stunned, or the server refused it.
                if (!act.IsFollowed && actor.Time < act.Start + act.KnownFor && !(JinwooMoves.IsBasic(act.Move) && casts.LastPunch(id) >= act.ReleaseTick - 1)) actor.CutOff(act);
                else if (JinwooMoves.IsBasic(act.Move) && TryPlace(act.TargetId, out MapPoint target)) actor.Aim(act, target, passed);
                if (act.Move == Move.Stun) act.End = actor.FromServer(stunnedUntil[actor.EntityId - EntityIds.FirstHero]);
            }
        }

        private static bool NewestIs(HeroActor actor, Move move)
        {
            for (int age = 0; age < HeroActor.RecentCount; age++)
                if (actor.Recent(age) is Act act && act.Move == move && actor.Time < act.End) return true;
            return false;
        }

        // He came into sight in the middle of Q, and only its blows are told. The first one seen is taken for the second of the five. The ticks between
        // the next ones say where he really is: nine to the next quick blow, sixteen to the cross.
        private void FindPlace(HeroActor actor, Act act, CastShow cast, double time)
        {
            if (cast.LastReleaseTick == act.LastRelease) return;
            int gap = cast.LastReleaseTick - act.LastRelease;
            act.LandsOn = act.LastRelease == 0 ? 14 : gap > 12 ? JinwooMoves.CrossHit : Math.Min(32, act.LandsOn + 9);
            act.LastRelease = cast.LastReleaseTick;
            act.Start = actor.Time - (time - cast.LastReleaseTick) - act.LandsOn;
            act.End = act.Start + Moves.Clip(Move.Q).Ticks;
        }

        /// <summary>What the server tells the player alone about his own hero: how long he is stunned, and how long the stolen power lasts.</summary>
        public void ReadOwn(SnapshotMessage newest, int heroId)
        {
            HeroActor actor = Actor(heroId);
            if (newest?.Own == null || actor == null || !actor.IsShown || !actor.Pose.IsAlive) return;
            int end = -1;
            for (int i = 0; i < newest.Own.Statuses.Count; i++)
                if (newest.Own.Statuses[i].Kind == StatusKind.Stun) end = Math.Max(end, newest.Own.Statuses[i].EndTick);
            if (end > newest.Tick)
            {
                stunnedUntil[heroId - EntityIds.FirstHero] = end;
                Stun(heroId, newest.Tick, end);
            }
            // It may also end early, or the event's shortest stun was too long.
            else if (stunnedUntil[heroId - EntityIds.FirstHero] < newest.Tick + ShortestStun - 2) stunnedUntil[heroId - EntityIds.FirstHero] = -1;

            if (newest.Own.DamageBuff is DamageBuff buff && buff.EndTick > newest.Tick && actor.Time > actor.PowerFrom + CastBook.Kit.W.Guard.Value.BuffTicks)
                actor.GainPower(actor.FromServer(buff.EndTick - CastBook.Kit.W.Guard.Value.BuffTicks));
        }

        /// <summary>The match is over, and the server said who won.</summary>
        public void Finish(Team? winner)
        {
            if (isOver || winner == null) return;
            isOver = true;
            foreach (HeroActor actor in actors)
            {
                if (actor == null || !actor.IsShown || !actor.Pose.IsAlive || actor.Pose.Team != winner) continue;
                Play(actor, actor.Begin(Move.Victory, actor.Time, actor.Pose.Facing), JinwooEffects.Victory);
            }
        }

        // ---- the fire ----------------------------------------------------------------------------------------------------------------

        private void Play(HeroActor actor, Act act, EffectRow[] rows) =>
            Play(new Show { Rows = rows, Of = actor, Act = act, Serial = act.Serial, Seed = act.Serial * 13 + actor.EntityId });

        private static double LongestAfter(EffectRow[] rows)
        {
            double last = 0;
            foreach (EffectRow row in rows) last = Math.Max(last, row.At + row.Life);
            return last;
        }

        private void Play(Show show)
        {
            int at = 0;
            for (int i = 0; i < shows.Length; i++)
            {
                if (shows[i].Rows == null)
                {
                    at = i;
                    break;
                }
                if (shows[i].Start < shows[at].Start) at = i;
            }
            shows[at] = show;
        }

        /// <summary>Takes away what is over.</summary>
        internal void Sweep()
        {
            for (int i = 0; i < shows.Length; i++)
            {
                ref Show show = ref shows[i];
                if (show.Rows == null) continue;
                double time = show.Of?.Time ?? Now;
                if (show.Act != null && show.Act.Serial != show.Serial || time >= show.Start + LongestAfter(show.Rows)) show = default;
            }
        }

        /// <summary>Where a hero or a unit is drawn.</summary>
        internal bool TryPlace(int id, out MapPoint place)
        {
            place = default;
            if (id == EntityIds.None) return false;
            if (Interpolation.TryFind(heroes, id, out HeroPose hero)) place = hero.Position;
            else if (DrawnUnits.TryFind(units, id, out UnitPose unit)) place = unit.Position;
            else return false;
            return true;
        }
    }
}
