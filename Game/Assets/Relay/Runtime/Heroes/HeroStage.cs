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
            public float Height;
            public bool IsAgain;       // not the first blow that this guard stopped
            public int Seed;

            /// <summary>Its tick 0. That of a move goes along when its place in it becomes clearer.</summary>
            public double Start => Act?.Start ?? Heard;
        }

        private struct Note
        {
            public int CastId, Start, LastRelease, Gap;
            public AbilitySlot? Slot;  // null for a basic attack
        }

        private readonly HeroActor[] everybody = new HeroActor[WorldState.SeatCount];
        private readonly HeroActor[] actors = new HeroActor[WorldState.SeatCount]; // null for a seat without a body
        private readonly BodyPose scratch;
        private readonly GuardDef guard; // the numbers of his that every player can read
        private readonly Show[] shows = new Show[MostShows];
        private readonly Note[] notes = new Note[MostNotes];
        private readonly double[] stunnedUntil = new double[WorldState.SeatCount]; // on the server's clock
        private readonly double[] shownStun = new double[WorldState.SeatCount]; // the latest end of a stun that was already shown
        private readonly List<CombatEventMessage> heard = new List<CombatEventMessage>();
        private readonly List<HeroCue> cues = new List<HeroCue>();
        private int nextNote, lastHitCast, lastHitTick, lastHitTarget;
        private bool isOver;
        private IReadOnlyList<HeroPose> heroes = Array.Empty<HeroPose>();
        private IReadOnlyList<UnitPose> units = Array.Empty<UnitPose>();

        /// <param name="body">His body.</param>
        /// <param name="moves">His moves.</param>
        /// <param name="isHis">For each seat whether Jinwoo sits there. The others keep their stand-in.</param>
        public HeroStage(HeroBody body, JinwooMoves moves, Func<int, bool> isHis)
        {
            guard = moves.Kit.W.Guard.Value;
            Moves = moves;
            scratch = new BodyPose(body.Names.Length);
            for (int seat = 0; seat < actors.Length; seat++) everybody[seat] = new HeroActor(body, moves);
            Seat(isHis);
        }

        /// <summary>The server said who is who. Everything begins anew.</summary>
        /// <param name="isHis">For each seat whether Jinwoo sits there.</param>
        public void Seat(Func<int, bool> isHis)
        {
            for (int seat = 0; seat < actors.Length; seat++) actors[seat] = isHis(seat) ? everybody[seat] : null;
            Forget();
        }

        /// <summary>Whether the dragon of this hero is drawn by his own body.</summary>
        public bool HasDragon(int entityId) => Has(entityId) && IsDragonShown;

        internal bool IsDragonShown { get; set; } = true;
        public JinwooMoves Moves { get; }
        public double Now { get; private set; }

        internal Show[] Shows => shows;

        /// <summary>What there is to hear of this frame. Read it after <see cref="Follow"/> and <see cref="ReadOwn"/>. The next frame makes it empty.</summary>
        public IReadOnlyList<HeroCue> Cues => cues;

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
                stunnedUntil[seat] = shownStun[seat] = -1;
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
            (lastHitCast, lastHitTick, lastHitTarget) = (e.CastId, e.Tick, e.TargetId);

            Act act = by.IsShown ? by.Of(e.CastId) : null;
            AbilitySlot? slot = known?.Slot;
            Move move = act?.Move ?? (slot == null ? Move.BasicRight : MoveOf(slot.Value));
            // The own attack runs under a number of its own until the server names it. It is the newest one of its kind.
            if (by.IsShown && act == null) act = NewestOf(by, move);
            if (act != null) move = act.Move;
            MoveClips clips = Moves.Of(move);
            int blow = BlowOf(clips, act, e.Tick, known);
            bool isLast = clips.IsLast(blow), isHeavy = isLast || clips.Def.Heavy;

            MapPoint facing = act?.Facing ?? by.Facing;
            float height = 1.15f;
            if (act != null && clips.Hits.Count > 0)
            {
                var (tick, isRight) = clips.Hits[blow];
                height = by.Fist(isRight, act.Start + tick, scratch).y;
                by.Pause(act, tick, isHeavy ? JinwooEffects.LookPauseHeavy : JinwooEffects.LookPauseLight);
            }
            if (!TryPlace(e.TargetId, out MapPoint place)) return;
            // What flies on alone comes from him, wherever he looks by now.
            if (clips.Hits.Count == 0 && by.IsShown && (place - by.Pose.Position).Length > 0.1f) facing = (place - by.Pose.Position).Normalized();
            Actor(e.TargetId)?.Flinch(Actor(e.TargetId).FromServer(e.Tick), isHeavy, facing);
            cues.Add(new HeroCue(e.Kind == SimEventKind.Executed ? CueKind.Executed : CueKind.Hit, move, e.SourceId, e.TargetId, blow, act?.Metres ?? 0f, Now - e.Tick, place));
            EffectRow[] rows = isLast ? clips.Def.Last : clips.Def.Hit;
            if (rows != null) Play(new Show { Rows = rows, Heard = e.Tick, Rides = e.TargetId, Facing = facing, Place = place, Height = height, Seed = e.CastId * 7 + e.Tick });
        }

        private static Move MoveOf(AbilitySlot slot) => slot == AbilitySlot.Q ? Move.Q : slot == AbilitySlot.W ? Move.W : slot == AbilitySlot.E ? Move.E : Move.R;

        private static Act NewestOf(HeroActor by, Move move)
        {
            for (int age = 0; age < HeroActor.RecentCount; age++)
            {
                Act act = by.Recent(age);
                if (act != null && (act.Move == move || JinwooMoves.IsBasic(act.Move) && JinwooMoves.IsBasic(move))) return act;
            }
            return null;
        }

        // Which blow of the move it was, by the ticks since it began. When nobody saw it begin, by the ticks since the blow before.
        private static int BlowOf(MoveClips move, Act act, int tick, Note? known)
        {
            int count = move.Hits.Count;
            if (count < 2) return 0;
            if (known is Note note && note.Start < 0 && act == null) return IsLongGap(move, note.Gap) ? count - 1 : 0;
            double at = known is Note seen && seen.Start >= 0 ? tick - seen.Start : act != null ? move.Hits[act.LandsOn].Tick : 0;
            int best = 0;
            for (int i = 1; i < count; i++)
                if (Math.Abs(move.Hits[i].Tick - at) < Math.Abs(move.Hits[best].Tick - at)) best = i;
            return best;
        }

        // The last blow of several is the one that takes longer to come.
        private static bool IsLongGap(MoveClips move, int ticks)
        {
            int last = move.Hits.Count - 1;
            return last > 1 && ticks > (move.Hits[last].Tick - move.Hits[last - 1].Tick + move.Hits[1].Tick - move.Hits[0].Tick) / 2;
        }

        private void Block(CombatEventMessage e)
        {
            HeroActor actor = Actor(e.TargetId);
            if (actor == null || !actor.IsShown || !actor.Pose.IsAlive) return;
            double start = actor.FromServer(e.Tick);
            Act held = GuardOf(actor);
            held ??= BehindHisArms(actor, start);
            actor.Shake(held, start);
            actor.GainPower(start);
            actor.Pause(held, start - held.Start, BlockPause);
            cues.Add(new HeroCue(CueKind.Blocked, Move.W, e.TargetId, e.SourceId, held.Parries - 1, 0f, Now - e.Tick, actor.Pose.Position));
            EffectRow[] rows = Moves.Of(Move.W).Def.Parry;
            if (rows != null) Play(new Show { Rows = rows, Of = actor, Heard = start, Facing = held.Facing, IsAgain = held.Parries > 1, Seed = e.CastId * 7 + e.Tick });
        }

        // They have been up for a while.
        private Act BehindHisArms(HeroActor actor, double time) => actor.Begin(Move.W, time - Moves.Of(Move.W).Ticks, actor.Pose.Facing);

        private Act GuardOf(HeroActor actor)
        {
            for (int age = 0; age < HeroActor.RecentCount; age++)
                if (actor.Recent(age) is Act act && act.Move == Move.W && actor.Time < act.End) return act;
            return null;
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
            ref double shown = ref shownStun[heroId - EntityIds.FirstHero];
            if (act == null || act.Move != Move.Stun || actor.Time >= act.End)
            {
                // The own hero lives a little ahead of the snapshots. His stun is over while the newest one still names it, and it does not begin again.
                if (end <= shown) return;
                act = actor.Begin(Move.Stun, actor.FromServer(from), actor.Pose.Facing);
                cues.Add(new HeroCue(CueKind.Stunned, Move.Stun, heroId, EntityIds.None, 0, 0f, Now - from, actor.Pose.Position));
            }
            act.End = actor.FromServer(end);
            shown = Math.Max(shown, end);
        }

        // ---- every frame -----------------------------------------------------------------------------------------------------------

        /// <summary>Call it every frame after the events: everybody goes to his place, what he began begins, and then the server's word is shown.</summary>
        /// <param name="shown">How far behind <paramref name="now"/> the places of the others are, in ticks.</param>
        public void Follow(IReadOnlyList<HeroPose> poses, IReadOnlyList<UnitPose> shownUnits, CastBook casts, double now, double shown)
        {
            heroes = poses;
            units = shownUnits;
            Now = now;
            cues.Clear();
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
                bool isNew = !actor.IsShown, wasAlive = actor.IsShown && actor.Pose.IsAlive;
                actor.Stand(pose, casts.TimeOf(id, now), now);
                double passed = isNew ? 0 : Math.Max(0, actor.Time - before);
                if (wasAlive && !pose.IsAlive) cues.Add(new HeroCue(CueKind.Died, Move.Death, id, EntityIds.None, 0, 0f, 0, pose.Position));
                if (pose.IsAlive) ReadMoves(actor, casts, now, now - shown, passed, isNew);
                else stunnedUntil[seat] = -1;
            }
            foreach (CombatEventMessage e in heard) Tell(e);
            heard.Clear();
            foreach (HeroActor actor in actors)
                if (actor != null && actor.IsShown) actor.Finish();
        }

        // Nothing of him is left in the fog, not even his dust: <see cref="Sweep"/> takes away the fire of a forgotten move. What he already did to somebody in sight stays.
        private void Hide(HeroActor actor)
        {
            stunnedUntil[actor.EntityId - EntityIds.FirstHero] = -1;
            actor.Forget(actor.EntityId);
        }

        private void ReadMoves(HeroActor actor, CastBook casts, double now, double behind, double passed, bool isNew)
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
                    Move move = MoveOf(cast.Slot);
                    act = actor.Begin(move, start + later, cast.Facing, cast.CastId);
                    act.KnownFor = cast.IsPart ? 0 : cast.EndTick - cast.StartTick - later - 1;
                    Start(actor, act);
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
                    float hit = Moves.Of(Move.BasicRight).Hits[0].Tick;
                    // His blow lands with the rules' own tick, wherever the windup was longer or shorter.
                    double start = actor.Time - (casts.TimeOf(id, now) - (windup.ReleaseTick - hit));
                    act = actor.BeginBasic(start, actor.Pose.Facing, windup.CastId, windup.TargetId);
                    act.KnownFor = hit - 0.5;
                    actor.Aim(act, TryPlace(windup.TargetId, out MapPoint at) ? at : actor.Pose.Position, 0);
                    Start(actor, act);
                }
                act.IsFollowed = true;
                act.ReleaseTick = windup.ReleaseTick;
            }
            for (int i = 0; i < casts.Shots.Count; i++)
            {
                ShotShow shot = casts.Shots[i];
                // He came into sight in the middle of the kick: the dragon says on which tick he is.
                if (shot.SourceId != id || actor.Of(shot.CastId) != null || IsAt(actor, Move.R)) continue;
                double leaves = Moves.Of(Move.R).ToRule(JinwooEffects.DragonFree), start = actor.Time - (now - shot.StartTick) - leaves;
                Start(actor, actor.Begin(Move.R, start, shot.Facing, shot.CastId));
            }

            // He came into sight behind his arms. Nobody says since when, only that they are up.
            if (isNew && actor.Pose.IsBlocking && GuardOf(actor) == null) Start(actor, BehindHisArms(actor, actor.Time));

            for (int age = 0; age < HeroActor.RecentCount; age++)
            {
                Act act = actor.Recent(age);
                if (act == null || actor.Time >= act.End) continue;
                if (Moves.Of(act.Move).Hold != null)
                {
                    // Held as long as the match shows it, and never longer than the guard is open. Who was found behind his arms has them up as long
                    // as every snapshot says so.
                    if (act.CastId == 0 ? !actor.Pose.IsBlocking : !act.IsFollowed || actor.Time >= act.Start + guard.WindowTicks) actor.Release(act, actor.Time);
                    continue;
                }
                // Gone before it could be over: he called it off, was stunned, or the server refused it.
                if (!act.IsFollowed && actor.Time < act.Start + act.KnownFor && !(JinwooMoves.IsBasic(act.Move) && casts.LastPunch(id) >= act.ReleaseTick - 1)) BreakOff(actor, act);
                else if (JinwooMoves.IsBasic(act.Move) && TryPlace(act.TargetId, out MapPoint target)) actor.Aim(act, target, passed);
                if (act.Move == Move.Stun) act.End = actor.FromServer(stunnedUntil[actor.EntityId - EntityIds.FirstHero]);
            }
        }

        private static bool IsAt(HeroActor actor, Move move)
        {
            for (int age = 0; age < HeroActor.RecentCount; age++)
                if (actor.Recent(age) is Act act && act.Move == move && actor.Time < act.End) return true;
            return false;
        }

        // He came into sight in the middle of a cast, and only its blows are told. The first one seen is taken for the second. The ticks between the
        // next ones say where he really is: the last blow takes longer to come than the others.
        private void FindPlace(HeroActor actor, Act act, CastShow cast, double time)
        {
            MoveClips move = Moves.Of(act.Move);
            if (cast.LastReleaseTick == act.LastRelease || move.Hits.Count < 2) return;
            int last = move.Hits.Count - 1;
            act.LandsOn = act.LastRelease == 0 ? 1 : IsLongGap(move, cast.LastReleaseTick - act.LastRelease) ? last : Math.Min(last - 1, act.LandsOn + 1);
            act.LastRelease = cast.LastReleaseTick;
            act.Start = actor.Time - (time - cast.LastReleaseTick) - move.Hits[act.LandsOn].Tick;
            act.End = act.Start + move.ToRule(move.Ticks);
        }

        /// <summary>What the server tells the player alone about his own hero: how long he is stunned, and how long the stolen power lasts.
        /// Call it after <see cref="Follow"/>: what is to be heard of it belongs to the same frame.</summary>
        public void ReadOwn(SnapshotMessage newest, int heroId)
        {
            HeroActor actor = Actor(heroId);
            if (newest?.Own == null || actor == null || !actor.IsShown || !actor.Pose.IsAlive) return;
            int end = -1;
            for (int i = 0; i < newest.Own.Statuses.Count; i++)
                if (newest.Own.Statuses[i].Kind == StatusKind.Stun) end = Math.Max(end, newest.Own.Statuses[i].EndTick);
            if (end > newest.Tick) Stun(heroId, newest.Tick, end);
            // It may also end early, or the event's shortest stun was too long.
            else if (stunnedUntil[heroId - EntityIds.FirstHero] < newest.Tick + ShortestStun - 2)
            {
                stunnedUntil[heroId - EntityIds.FirstHero] = -1;
                shownStun[heroId - EntityIds.FirstHero] = Math.Min(shownStun[heroId - EntityIds.FirstHero], newest.Tick);
            }

            if (newest.Own.DamageBuff is DamageBuff buff && buff.EndTick > newest.Tick && actor.Time > actor.PowerFrom + guard.BuffTicks)
                actor.GainPower(actor.FromServer(buff.EndTick - guard.BuffTicks));
        }

        /// <summary>The match is over, and the server said who won.</summary>
        public void Finish(Team? winner)
        {
            if (isOver || winner == null) return;
            isOver = true;
            foreach (HeroActor actor in actors)
            {
                if (actor == null || !actor.IsShown || !actor.Pose.IsAlive || actor.Pose.Team != winner) continue;
                Start(actor, actor.Begin(Move.Victory, actor.Time, actor.Pose.Facing));
            }
        }

        // ---- the fire ----------------------------------------------------------------------------------------------------------------

        // Something of his own begins, with all that goes with it.
        private void Start(HeroActor actor, Act act)
        {
            cues.Add(new HeroCue(CueKind.Began, act.Move, actor.EntityId, act.TargetId, 0, act.Metres, actor.Time - act.Start, actor.Pose.Position));
            Play(actor, act);
        }

        private void BreakOff(HeroActor actor, Act act)
        {
            actor.CutOff(act);
            cues.Add(new HeroCue(CueKind.BrokenOff, act.Move, actor.EntityId, act.TargetId, 0, act.Metres, 0, actor.Pose.Position));
        }

        private void Play(HeroActor actor, Act act)
        {
            EffectRow[] rows = Moves.Of(act.Move).Def.Rows;
            if (rows == null) return;
            Play(new Show { Rows = rows, Of = actor, Act = act, Serial = act.Serial, Seed = act.Serial * 13 + actor.EntityId });
        }

        private double LongestAfter(EffectRow[] rows, Act act)
        {
            double last = 0;
            foreach (EffectRow row in rows) last = Math.Max(last, (act == null ? row.At : Moves.Of(act.Move).ToRule(row.At)) + row.Life);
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
                if (show.Act != null && show.Act.Serial != show.Serial || time >= show.Start + LongestAfter(show.Rows, show.Act) && !IsHeld(show, time)) show = default;
            }
        }

        // Some rows go on as long as the arms are up.
        private static bool IsHeld(in Show show, double time)
        {
            if (show.Act == null || time >= show.Act.Released || time >= show.Act.End) return false;
            foreach (EffectRow row in show.Rows)
                if (row.Held) return true;
            return false;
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
