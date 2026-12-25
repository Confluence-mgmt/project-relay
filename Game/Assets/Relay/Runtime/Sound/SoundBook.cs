using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// Turns what happens in the match into sound. What a hero begins sounds with his picture, for the own one on the press. That something hit, was
    /// blocked, stunned or killed sounds only when the server has said so (docs/MUST-HOLD.md, line 3). It is told nothing that is not on the screen
    /// or public, so nobody hears an enemy in the fog.
    /// </summary>
    public sealed class SoundBook
    {
        private const int MostActs = 64, MostNotes = 64, MostHits = 32, MostCrits = 16, MostAsked = 16, OwnersEach = 4;

        // A later blow on the same block. None is held for longer.
        private const int SameBlockTicks = 90;

        // What is older than this when it comes, came after a gap: the window hung, or the connection did. Nobody wants to hear the past at once.
        internal const int StaleTicks = 15;

        // The server's word for a press that was heard at once comes within this time, or never.
        private const double PressSeconds = 1;

        // A cast that is known to the picture. Only for heroes without a body: for the others HeroStage does this.
        private struct Act
        {
            public int CastId, HeroId, Frame;
            public Move Move;
            public double Start, End;
        }

        private struct Note
        {
            public int CastId, Start;
            public Move Move;
        }

        // Of one blow only one hit sounds, however many it touches: that on the most important one.
        private struct Hit
        {
            public int HeroId, Blow, TargetId, Tick;
            public Move Move;
            public bool IsLast;
            public MapPoint Place;
        }

        private readonly SoundPlayer player;
        private readonly SoundSigns signs;
        private readonly List<CombatEventMessage> heard = new List<CombatEventMessage>(64);
        private readonly Act[] acts = new Act[MostActs];
        private readonly Note[] notes = new Note[MostNotes];
        private readonly Hit[] hits = new Hit[MostHits];
        private readonly bool[] isFlying = new bool[WorldState.SeatCount], wasAlive = new bool[WorldState.SeatCount];
        private readonly int[] lastBlocked = new int[WorldState.SeatCount], lastStunned = new int[WorldState.SeatCount];
        private readonly (int HeroId, int Tick)[] crits = new (int, int)[MostCrits];
        private double pressedAt, clock;
        private AbilitySlot pressed;
        private bool isJustPressed;

        // What was asked for between two frames: a click, or an item of this hero. It is played in the next one, which knows what time it is.
        private readonly (Sound Sound, int HeroId)[] asked = new (Sound, int)[MostAsked];
        private int askedCount;
        private int newestTick, critCount, hitCount, nextNote, frame, fallen, me, lastCoin;
        private bool isKnown, isOver;
        private MapPoint ear;
        private DuelSession session;
        private HeroStage stage;
        private IReadOnlyList<HeroPose> heroes;
        private IReadOnlyList<UnitPose> units;

        public SoundBook(SoundPlayer player)
        {
            this.player = player ?? throw new ArgumentNullException(nameof(player));
            signs = new SoundSigns(player);
            Forget();
        }

        /// <summary>Another match.</summary>
        public void Forget()
        {
            player.Silence();
            signs.Forget();
            heard.Clear();
            Array.Clear(acts, 0, acts.Length);
            Array.Clear(notes, 0, notes.Length);
            Array.Clear(isFlying, 0, isFlying.Length);
            Array.Clear(wasAlive, 0, wasAlive.Length);
            for (int seat = 0; seat < WorldState.SeatCount; seat++) lastBlocked[seat] = lastStunned[seat] = -1000;
            hitCount = critCount = fallen = 0;
            lastCoin = -1000;
            pressedAt = -PressSeconds;
            isJustPressed = false;
            askedCount = 0;
            isKnown = isOver = false;
            ear = default;
        }

        /// <summary>Tell it every event once, in order, before <see cref="Follow"/>.</summary>
        public void Hear(CombatEventMessage e) => heard.Add(e);

        /// <summary>
        /// Whether a blow was a critical one. No message says so yet: whoever puts it on the wire says here which flag it is, and the bite is heard. Only
        /// ever from the server's word, because nobody may know of a crit before it lands (ruling R123).
        /// </summary>
        public Func<CombatEventMessage, bool> IsCrit { get; set; } = _ => false;

        /// <summary>The passive of an item of this hero has worked, says the server. Nothing is heard of a hero who is not in sight.</summary>
        public void Worked(int heroId) => Ask(Sound.ItemSign, heroId);

        /// <summary>Something of the interface: a window, a purchase, a choice.</summary>
        public void Click(Sound sound) => Ask(sound, EntityIds.None);

        private void Ask(Sound sound, int heroId)
        {
            if (askedCount < asked.Length) asked[askedCount++] = (sound, heroId);
        }

        private void PlayAsked()
        {
            for (int i = 0; i < askedCount; i++)
            {
                var (sound, heroId) = asked[i];
                if (heroId == EntityIds.None) player.Play(sound);
                else if (Interpolation.TryFind(heroes, heroId, out HeroPose hero)) Play(sound, hero.Position, heroId == me, SoundTable.OtherHero);
            }
            askedCount = 0;
            if (!isJustPressed) return;
            isJustPressed = false;
            pressedAt = clock;
            Begin(me, MoveOf(pressed), 0);
        }

        /// <summary>
        /// The player pressed an ability, and it goes to the server. Most of them this client plays ahead by itself, and then they sound with their picture.
        /// One that is over at once, Kite's Turn, is not among those: it is heard here if nothing stands in its way, and not again when the answer comes.
        /// </summary>
        public void Pressed(AbilitySlot slot, DuelSession now, IReadOnlyList<HeroPose> poses)
        {
            SnapshotMessage newest = now.Client.State.Newest;
            int id = now.Client.HeroId;
            // The answer to the first press is still on its way. The second one does nothing.
            if (slot == pressed && (isJustPressed || clock - pressedAt < PressSeconds)) return;
            if (newest?.Own == null || HeroKit.Of(now.Client, id).Ability(slot)?.ControlTick != 0 || !now.Own.Buttons[(int)slot].IsReady || now.Client.Own?.Cast != null) return;
            if (!Interpolation.TryFind(poses, id, out HeroPose hero) || !hero.IsAlive) return;
            for (int i = 0; i < newest.Own.Statuses.Count; i++)
                if (newest.Own.Statuses[i].Kind == StatusKind.Stun && newest.Own.Statuses[i].EndTick > newest.Tick) return;
            (pressed, isJustPressed) = (slot, true);
        }

        /// <summary>Call it every frame, when everybody has his place.</summary>
        /// <param name="shown">The heroes with a body of their own. Null when there are none.</param>
        /// <param name="seconds">Of the window.</param>
        /// <param name="passed">Since the last frame.</param>
        public void Follow(DuelSession shownSession, HeroStage shown, IReadOnlyList<HeroPose> poses, MatchView match, double seconds, double passed)
        {
            session = shownSession;
            stage = shown;
            heroes = poses;
            units = match.Units;
            me = session.Client.HeroId;
            newestTick = session.Client.State.Newest?.Tick ?? 0;
            clock = seconds;
            player.Tell(seconds);
            frame++;
            if (Interpolation.TryFind(poses, me, out HeroPose own)) ear = own.Position;
            PlayAsked();

            if (stage != null)
                for (int i = 0; i < stage.Cues.Count; i++) Read(stage.Cues[i]);
            FollowCasts();
            for (int i = 0; i < heard.Count; i++) Tell(heard[i]);
            heard.Clear();
            for (int i = 0; i < hitCount; i++) Strike(hits[i]);
            hitCount = critCount = 0;
            FollowDragons();
            FollowDeaths();
            FollowField(match);
            signs.Follow(session, poses, match, ear);
            FollowEnd();
            player.Update(seconds, passed);
        }

        // ---- a hero's own moves ------------------------------------------------------------------------------------------------------

        private HeroKind KindOf(int heroId) => HeroKit.KindOf(session.Casts.KitOf(heroId));

        private bool HasBody(int heroId) => stage != null && stage.Has(heroId);

        // What can be taken back of one hero: his move, and the flight of his dragon, which goes on without him.
        private static int OwnerOf(int heroId, bool isFlight) => heroId * OwnersEach + (isFlight ? 1 : 0);

        private bool IsStale(double tick) => tick < newestTick - StaleTicks;

        private void Read(in HeroCue cue)
        {
            // A move that began long ago may still have something to come. What the server said of a blow is over.
            bool isWord = cue.Kind != CueKind.Began && cue.Kind != CueKind.BrokenOff && cue.Kind != CueKind.Died;
            if (isWord && IsStale(stage.Now - cue.Late)) return;
            switch (cue.Kind)
            {
                case CueKind.Began:
                    Begin(cue.HeroId, cue.Move, cue.Late);
                    break;
                case CueKind.BrokenOff:
                    BreakOff(cue.HeroId);
                    break;
                case CueKind.Hit:
                case CueKind.Executed:
                    Add(new Hit { HeroId = cue.HeroId, Move = cue.Move, Blow = cue.Blow, TargetId = cue.TargetId, Tick = (int)Math.Round(stage.Now - cue.Late), IsLast = cue.Kind == CueKind.Executed, Place = cue.Place });
                    break;
                case CueKind.Blocked:
                    Block(cue.HeroId, cue.TargetId, cue.Blow > 0, cue.Place);
                    break;
                case CueKind.Stunned:
                    Begin(cue.HeroId, Move.Stun, 0);
                    break;
                case CueKind.Died:
                    Die(cue.HeroId);
                    break;
            }
        }

        // The rows of a move that need nobody's word.
        private void Begin(int heroId, Move move, double late)
        {
            SoundRow[] rows = SoundMix.Of(KindOf(heroId), move);
            if (rows == null || !Interpolation.TryFind(heroes, heroId, out HeroPose hero)) return;
            bool isStun = move == Move.Stun;
            foreach (SoundRow row in rows)
            {
                if (row.Hit > 0) continue;
                bool isFlight = SoundTable.Sounds[(int)row.Sound].Flight;
                Play(row.Sound, hero.Position, heroId == me, SoundTable.OtherHero, (row.At - late) / Simulation.TicksPerSecond, isStun || move == Move.Death ? SoundPlayer.Nobody : OwnerOf(heroId, isFlight));
            }
        }

        private void BreakOff(int heroId)
        {
            player.Stop(OwnerOf(heroId, false));
            player.Stop(OwnerOf(heroId, true), isPlayingToo: false);
        }

        private void Die(int heroId)
        {
            BreakOff(heroId);
            Begin(heroId, Move.Death, 0);
        }

        private void FollowDragons()
        {
            for (int seat = 0; seat < isFlying.Length; seat++)
            {
                bool flies = false;
                var shots = session.Casts.Shots;
                for (int i = 0; i < shots.Count; i++) flies |= shots[i].SourceId == EntityIds.FirstHero + seat;
                if (isFlying[seat] && !flies) player.Stop(OwnerOf(EntityIds.FirstHero + seat, true));
                isFlying[seat] = flies;
            }
        }

        // ---- heroes without a body ------------------------------------------------------------------------------------------------------

        private static Move MoveOf(AbilitySlot slot) => slot == AbilitySlot.Q ? Move.Q : slot == AbilitySlot.W ? Move.W : slot == AbilitySlot.E ? Move.E : Move.R;

        private void FollowCasts()
        {
            CastBook book = session.Casts;
            double now = session.Picture.Now;
            for (int i = 0; i < book.Casts.Count; i++)
            {
                CastShow cast = book.Casts[i];
                // Nobody knows on which of its ticks a cast is that was begun out of sight. Only its blows are heard.
                if (HasBody(cast.SourceId) || cast.IsPart) continue;
                int ends = session.Casts.KitOf(cast.SourceId).Ability(cast.Slot).LastEffectTick;
                See(cast.CastId, cast.SourceId, MoveOf(cast.Slot), cast.StartTick, cast.StartTick + ends, book.TimeOf(cast, now));
            }
            for (int i = 0; i < book.Windups.Count; i++)
            {
                WindupShow windup = book.Windups[i];
                if (HasBody(windup.SourceId)) continue;
                // A windup may be longer or shorter than the table says. The blow is where they meet.
                See(windup.CastId, windup.SourceId, Move.BasicRight, windup.ReleaseTick - session.Casts.KitOf(windup.SourceId).Basic.WindupTicks, windup.ReleaseTick - 0.5, book.TimeOf(windup.SourceId, now));
            }
            for (int i = 0; i < acts.Length; i++)
            {
                ref Act act = ref acts[i];
                if (act.HeroId == 0 || act.Frame == frame) continue;
                // Gone before it could be over: called off, stunned, refused.
                if (book.TimeOf(act.HeroId, now) < act.End) BreakOff(act.HeroId);
                act = default;
            }
        }

        private void See(int castId, int heroId, Move move, double start, double end, double time)
        {
            int free = -1;
            for (int i = 0; i < acts.Length; i++)
            {
                if (acts[i].HeroId == heroId && acts[i].CastId == castId)
                {
                    acts[i].Frame = frame;
                    return;
                }
                if (acts[i].HeroId == 0) free = i;
            }
            if (free < 0) return;
            acts[free] = new Act { CastId = castId, HeroId = heroId, Move = move, Start = start, End = end, Frame = frame };
            if (heroId == me && castId > 0 && move == MoveOf(pressed) && clock - pressedAt < PressSeconds)
            {
                pressedAt = -PressSeconds; // this is the answer to it
                return;
            }
            Begin(heroId, move, time - start);
        }

        private void Know(int castId, Move move, int start)
        {
            for (int i = 0; i < notes.Length; i++)
                if (notes[i].CastId == castId) return;
            nextNote = (nextNote + 1) % notes.Length;
            notes[nextNote] = new Note { CastId = castId, Move = move, Start = start };
        }

        private void Tell(CombatEventMessage e)
        {
            if (IsStale(e.Tick)) return;
            if (critCount < crits.Length && IsCrit(e)) crits[critCount++] = (e.SourceId, e.Tick);
            switch (e.Kind)
            {
                case SimEventKind.AttackStarted:
                    Know(e.CastId, Move.BasicRight, e.Tick);
                    break;
                case SimEventKind.CastStarted:
                case SimEventKind.CastReleased:
                    Know(e.CastId, MoveOf((AbilitySlot)e.Amount), e.Tick);
                    break;
                case SimEventKind.Damage:
                case SimEventKind.ShieldDamaged:
                case SimEventKind.Executed:
                    // Those of a hero with a body come as his cues. What units do is heard when they strike.
                    if (EntityIds.IsHero(e.SourceId) ? !HasBody(e.SourceId) : e.SourceId == EntityIds.None && EntityIds.IsHero(e.TargetId)) Add(e);
                    break;
                case SimEventKind.Blocked:
                    if (EntityIds.IsHero(e.TargetId) && !HasBody(e.TargetId) && TryPlace(e.TargetId, out MapPoint place))
                    {
                        ref int last = ref lastBlocked[e.TargetId - EntityIds.FirstHero];
                        Block(e.TargetId, e.SourceId, e.Tick - last < SameBlockTicks, place);
                        last = e.Tick;
                    }
                    break;
                case SimEventKind.StatusApplied:
                    if ((StatusKind)e.Amount == StatusKind.Stun && EntityIds.IsHero(e.TargetId) && !HasBody(e.TargetId) && e.Tick != lastStunned[e.TargetId - EntityIds.FirstHero])
                    {
                        lastStunned[e.TargetId - EntityIds.FirstHero] = e.Tick;
                        Begin(e.TargetId, Move.Stun, 0);
                    }
                    break;
            }
        }

        private void Add(CombatEventMessage e)
        {
            if (!TryPlace(e.TargetId, out MapPoint place)) return;
            var hit = new Hit { HeroId = e.SourceId, Move = Move.BasicRight, TargetId = e.TargetId, Tick = e.Tick, IsLast = e.Kind == SimEventKind.Executed, Place = place };
            foreach (Note note in notes)
                if (note.CastId == e.CastId) (hit.Move, hit.Blow) = (note.Move, BlowOf(e.SourceId, note.Move, e.Tick - note.Start));
            Add(hit);
        }

        // Which blow of the move this was, by the ticks since it began.
        private int BlowOf(int heroId, Move move, int ticks)
        {
            SoundRow[] rows = SoundMix.Of(HeroKit.KindOf(session.Casts.KitOf(heroId)), move);
            int best = 0;
            float nearest = float.MaxValue;
            for (int i = 0; rows != null && i < rows.Length; i++)
                if (rows[i].Hit > 0 && Math.Abs(rows[i].At - ticks) < nearest) (best, nearest) = (rows[i].Hit - 1, Math.Abs(rows[i].At - ticks));
            return best;
        }

        // ---- the server's word ------------------------------------------------------------------------------------------------------------

        private static int WeightOf(int targetId) => EntityIds.IsHero(targetId) ? 3 : EntityIds.IsStructure(targetId) ? 2 : EntityIds.IsCamp(targetId) ? 1 : 0;

        private void Add(in Hit hit)
        {
            for (int i = 0; i < hitCount; i++)
            {
                ref Hit old = ref hits[i];
                if (old.HeroId != hit.HeroId || old.Move != hit.Move || old.Blow != hit.Blow || Math.Abs(old.Tick - hit.Tick) > 1) continue;
                bool isLast = old.IsLast || hit.IsLast;
                if (hit.TargetId == me || old.TargetId != me && WeightOf(hit.TargetId) > WeightOf(old.TargetId)) old = hit;
                old.IsLast = isLast;
                return;
            }
            if (hitCount < hits.Length) hits[hitCount++] = hit;
        }

        private void Strike(in Hit hit)
        {
            bool isMine = hit.HeroId == me || hit.TargetId == me;
            SoundRow[] rows = SoundMix.Of(EntityIds.IsHero(hit.HeroId) ? KindOf(hit.HeroId) : HeroKind.Jinwoo, hit.Move);
            if (rows == null) return;
            foreach (SoundRow row in rows)
            {
                if (row.Hit != hit.Blow + 1) continue;
                Sound sound = EntityIds.IsMinion(hit.TargetId) ? row.Minion : EntityIds.IsStructure(hit.TargetId) ? row.Gate : row.Sound;
                Play(sound, hit.Place, isMine, SoundTable.OtherHero, take: hit.Blow);
                if (row.Crit is Sound crit && WasCrit(hit)) Play(crit, hit.Place, isMine, SoundTable.OtherHero);
                if (hit.IsLast && row.Also is Sound also) Play(also, hit.Place, isMine, SoundTable.OtherHero);
            }
        }

        private bool WasCrit(in Hit hit)
        {
            for (int i = 0; i < critCount; i++)
                if (crits[i].HeroId == hit.HeroId && Math.Abs(crits[i].Tick - hit.Tick) <= 1) return true;
            return false;
        }

        private void Block(int heroId, int byId, bool isAgain, MapPoint place)
        {
            SoundRow row = SoundTable.Moves[(int)SoundMove.WParry][0];
            Play(isAgain ? row.Again : row.Sound, place, heroId == me || byId == me, SoundTable.OtherHero);
        }

        private void FollowDeaths()
        {
            for (int i = 0; i < heroes.Count; i++)
            {
                int seat = heroes[i].EntityId - EntityIds.FirstHero;
                if (wasAlive[seat] && !heroes[i].IsAlive && !HasBody(heroes[i].EntityId)) Die(heroes[i].EntityId);
                wasAlive[seat] = heroes[i].IsAlive;
            }
        }

        // ---- the field ----------------------------------------------------------------------------------------------------------------------

        private void FollowField(MatchView match)
        {
            var blows = match.Fights.Blows;
            for (int i = 0; i < blows.Count; i++)
            {
                UnitBlow blow = blows[i];
                Sound sound = blow.Kind == UnitKind.Gate || blow.Kind == UnitKind.Core ? Sound.GateShot : blow.Kind == UnitKind.Camp ? Sound.CampStrike
                    : blow.Kind == UnitKind.RangedMinion ? Sound.MinionShot : blow.Kind == UnitKind.SiegeRam ? Sound.GateHit : Sound.MinionClash;
                Play(sound, blow.Place, blow.TargetId == me, SoundTable.Units);
            }

            for (int i = 0; i < match.Told.Count; i++)
            {
                AnnouncementMessage told = match.Told[i];
                if (IsStale(told.Tick)) continue;
                if (told.Kind == MatchEventKind.GoldEarned && told.UnitId == me && told.Tick != lastCoin)
                {
                    lastCoin = told.Tick;
                    foreach (SoundRow row in SoundTable.Moves[(int)SoundMove.Gold]) player.Play(row.Sound, row.At / Simulation.TicksPerSecond);
                }
                else if (told.Kind == MatchEventKind.HeroFell && told.OtherId == me && told.UnitId != me) player.Play(Sound.Takedown);
                else if (told.Kind == MatchEventKind.SlamLanded && told.Place is Vec2 place) Play(Sound.Slam, MapPoint.From(place), false, 0f);
            }

            // Whoever comes later does not hear what fell long ago.
            var gone = match.Panel.Fallen;
            for (; fallen < gone.Count; fallen++)
                if (isKnown) Play(Sound.GateFall, TryPlace(gone[fallen], out MapPoint gate) ? gate : ear, false, 0f, leastGain: 0.35f);
            isKnown |= match.Panel.IsMatch;

            for (int i = 0; i < match.SmithSaid.Count; i++)
                if (!IsStale(match.SmithSaid[i].Tick)) Say(match.SmithSaid[i]);
        }

        // All of it is public, so the great moments are heard on the whole map, only quieter.
        private void Say(SmithEventMessage said)
        {
            Sound? sound = said.Kind switch
            {
                SmithEventKind.Warned => Sound.SmithWarn,
                SmithEventKind.WindupStarted => Sound.SmithWindup,
                SmithEventKind.WaveLeft or SmithEventKind.ReturnLeft => Sound.SmithStrike,
                SmithEventKind.SealBroken => Sound.SealBreak,
                SmithEventKind.Kneeled => Sound.SmithKneel,
                SmithEventKind.ClaimStarted => Sound.ClaimStart,
                SmithEventKind.ClaimBroken => Sound.ClaimBroken,
                SmithEventKind.Claimed => Sound.Claimed,
                _ => null,
            };
            if (sound is Sound known)
                Play(known, MapPoint.From(SmithState.Place), said.HeroId == me, 0f, leastGain: said.Kind == SmithEventKind.Warned || said.Kind == SmithEventKind.Kneeled || said.Kind == SmithEventKind.Claimed ? 0.35f : 0f);
        }

        private void FollowEnd()
        {
            if (isOver || !(session.Client.State.Result is FinishMessage result)) return;
            isOver = true;
            Team? winner = result.Outcome == MatchOutcome.BlueWins ? Team.Blue : result.Outcome == MatchOutcome.RedWins ? Team.Red : (Team?)null;
            if (winner is Team team) player.Play(team == DuelInput.TeamOf(session.Client) ? Sound.Victory : Sound.Defeat);
        }

        // ---- where it is heard -------------------------------------------------------------------------------------------------------------------

        private bool TryPlace(int id, out MapPoint place)
        {
            place = default;
            if (Interpolation.TryFind(heroes, id, out HeroPose hero)) place = hero.Position;
            else if (DrawnUnits.TryFind(units, id, out UnitPose unit)) place = unit.Position;
            else return false;
            return true;
        }

        private void Play(Sound sound, MapPoint place, bool isMine, float othersBy, double inSeconds = 0, int owner = SoundPlayer.Nobody, int take = 0, float leastGain = 0f)
        {
            MapPoint way = place - ear;
            float metres = way.Length;
            player.Play(sound, inSeconds, Math.Max(leastGain, SoundMix.Gain(isMine ? 0f : othersBy, metres)), SoundMix.Side(way.X), SoundMix.Dullness(metres), owner, take);
        }
    }
}
