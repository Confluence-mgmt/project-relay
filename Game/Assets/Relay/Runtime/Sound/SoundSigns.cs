using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// What is heard before it happens, and the clock of the match. A danger is only told when the player can see it too: every sign here is made from a
    /// hero, a shot, a seam or a gate that the server shows him, or from the clock and the Smith, which are public. The strongest sign is kept for what
    /// can kill him (SPEC section 18).
    /// </summary>
    internal sealed class SoundSigns
    {
        private const int Remembered = 16, StructureCount = EntityIds.FirstCamp - EntityIds.FirstStructure;

        // A gate shoots once a second. After this long without him it has turned to somebody else.
        private const int ForgetsTicks = 60;

        // Whoever is there from the start hears the first wave. Later it is long gone.
        private const int StartTicks = 90;

        // Less than a quarter is little. It is said again only after he has had more than a third.
        private const float Little = 0.25f, Enough = 0.35f;

        // Nobody knows the armor, the level and the items that count in the end. A blow that would take two thirds of his health as it stands in the kit may
        // take all of it. And a gate goes on shooting.
        private const float CanBeWorse = 1.5f, GateShots = 2f;

        private const float BodyMetres = 0.5f;

        private readonly SoundPlayer player;
        private readonly int[] told = new int[Remembered]; // casts and seams that he was warned of
        private readonly int[] turned = new int[StructureCount];
        private int nextTold, lastTick, smithRams;
        private bool isLow;
        private readonly SmithLane?[] pings = new SmithLane?[WorldState.SeatCount];

        public SoundSigns(SoundPlayer player) => this.player = player;

        public void Forget()
        {
            Array.Clear(told, 0, told.Length);
            Array.Clear(pings, 0, pings.Length);
            for (int i = 0; i < turned.Length; i++) turned[i] = -ForgetsTicks;
            nextTold = 0;
            lastTick = smithRams = -1;
            isLow = false;
        }

        /// <summary>Call it every frame.</summary>
        public void Follow(DuelSession session, IReadOnlyList<HeroPose> heroes, MatchView match, MapPoint ear)
        {
            SnapshotMessage newest = session.Client.State.Newest;
            if (newest == null || session.Client.State.Result != null) return;
            int me = session.Client.HeroId;
            if (Interpolation.TryFind(newest, me, out HeroSnapshot own) && own.Hp > 0 && Interpolation.TryFind(heroes, me, out HeroPose pose))
            {
                int health = own.Hp;
                for (int i = 0; newest.Own != null && i < newest.Own.Shields.Count; i++) health += newest.Own.Shields[i].Amount;
                FollowUltimates(session, heroes, pose, health, own.MaxHp, ear);
                FollowSeams(newest, pose, health, ear);
                FollowGates(newest, own, me, health, ear);
                FollowHealth(own);
            }
            else isLow = false;
            if (newest.Match != null) FollowClock(newest);
            FollowRecalls(newest.Tick, match, heroes, me, ear);
            FollowPings(newest, own.Team);
            lastTick = newest.Tick;
        }

        // ---- danger ---------------------------------------------------------------------------------------------------------------------------

        private void FollowUltimates(DuelSession session, IReadOnlyList<HeroPose> heroes, in HeroPose me, int health, int most, MapPoint ear)
        {
            CastBook book = session.Casts;
            for (int i = 0; i < book.Casts.Count; i++)
            {
                CastShow cast = book.Casts[i];
                // Until a snapshot from after the press is here, its way is where he looked before and not where he aims.
                if (cast.Slot != AbilitySlot.R || !cast.IsFacingFinal || WasTold(cast.CastId) || !Interpolation.TryFind(heroes, cast.SourceId, out HeroPose foe) || foe.Team == me.Team) continue;
                AbilityDef ability = book.KitOf(cast.SourceId).R;
                if (!(ability.Shot is ShotDef shot) || session.Picture.Now >= cast.StartTick + shot.ReleaseTick) continue;
                // He leaps before he lets go, so it starts further on.
                float reach = (shot.RangeMm + (ability.Dash?.DistanceMm ?? 0)) / 1000f;
                if (IsInTheWay(book, foe.Position, cast.Facing, shot, reach, me.Position)) Warn(cast.CastId, shot, health, most, foe.Position, ear);
            }
            // One in the air that he walks into.
            for (int i = 0; i < book.Shots.Count; i++)
            {
                ShotShow shot = book.Shots[i];
                if (WasTold(shot.CastId) || LineUp.TeamOf(shot.SourceId - EntityIds.FirstHero) == me.Team || !IsUltimate(book, shot)) continue;
                MapPoint at = shot.PositionAt(session.Picture.Now);
                float left = (float)((shot.EndTick - session.Picture.Now) * CastBook.PerTick(shot.Def.SpeedMmPerSec));
                if (left > 0f && IsInTheWay(book, at, shot.Facing, shot.Def, left, me.Position)) Warn(shot.CastId, shot.Def, health, most, at, ear);
            }
        }

        // The straight shots of a hero are his Q and his R, and those differ in what they do.
        private static bool IsUltimate(CastBook book, ShotShow shot) => book.KitOf(shot.SourceId).R.Shot is ShotDef own && own.Damage == shot.Def.Damage && own.RangeMm == shot.Def.RangeMm;

        private static bool IsInTheWay(CastBook book, MapPoint from, MapPoint way, in ShotDef shot, float reach, MapPoint me)
        {
            MapPoint to = me - from;
            float along = to.X * way.X + to.Y * way.Y, aside = Math.Abs(to.X * way.Y - to.Y * way.X);
            if (along < 0f || along > reach + BodyMetres || aside > shot.WidthMm / 2000f + BodyMetres) return false;
            return book.FreeWay(from, way, (int)(along * 1000f)) >= along - BodyMetres; // no wall between
        }

        private void Warn(int castId, in ShotDef shot, int health, int most, MapPoint from, MapPoint ear)
        {
            Note(castId);
            // Whoever is left with too little is finished off.
            bool canKill = health <= shot.Damage * CanBeWorse + most * (shot.ExecuteBelowBp / 10_000f);
            Say(canKill ? Sound.DangerDeadly : Sound.DangerAimed, from, ear);
        }

        // Where a wall comes out of the ground. It hurts whoever stands near its middle line.
        private void FollowSeams(SnapshotMessage newest, in HeroPose me, int health, MapPoint ear)
        {
            WallDef wall = BraumKit.Hero.R.Wall.Value; // only one hero raises walls, and the snapshot has nothing of what hurts
            for (int i = 0; i < newest.Ramparts.Count; i++)
            {
                RampartSnapshot seam = newest.Ramparts[i];
                int name = -seam.RiseTick; // casts count up from 1
                if (seam.Team == me.Team || newest.Tick > seam.RiseTick || WasTold(name)) continue;
                MapPoint place = MapPoint.From(seam.Place), across = MapPoint.From(seam.Aim).Normalized(), to = me.Position - place;
                float along = Math.Max(0f, Math.Abs(to.X * across.Y - to.Y * across.X) - seam.LengthMm / 2000f), aside = to.X * across.X + to.Y * across.Y;
                if (Math.Sqrt(along * along + aside * aside) > wall.HurtsWithinMm / 1000f) continue;
                Note(name);
                Say(health <= wall.Damage * CanBeWorse ? Sound.DangerDeadly : Sound.DangerAimed, place, ear);
            }
        }

        private void FollowGates(SnapshotMessage newest, in HeroSnapshot own, int me, int health, MapPoint ear)
        {
            if (newest.Match == null || newest.Tick == lastTick) return;
            var units = newest.Match.Units;
            for (int i = 0; i < units.Count; i++)
            {
                UnitSnapshot unit = units[i];
                if (!EntityIds.IsStructure(unit.Id) || unit.Hp <= 0 || !(unit.Attack is UnitAttack attack)) continue;
                ref int last = ref turned[unit.Id - EntityIds.FirstStructure];
                if (attack.TargetId != me)
                {
                    last = -ForgetsTicks;
                    continue;
                }
                bool isNew = newest.Tick - last >= ForgetsTicks;
                last = newest.Tick;
                if (isNew) Say(health <= LaneNumbers.Of(unit.Kind).Damage * GateShots ? Sound.DangerDeadly : Sound.DangerGate, MapPoint.From(unit.Position), ear);
            }
        }

        private void FollowHealth(in HeroSnapshot own)
        {
            float part = own.Hp / (float)own.MaxHp;
            if (part < Little && !isLow) player.Play(Sound.LowHealth);
            if (part < Little) isLow = true;
            else if (part > Enough) isLow = false;
        }

        // A danger is heard in full wherever it comes from, from its side. How far away it is does not make it smaller.
        private void Say(Sound sign, MapPoint from, MapPoint ear) => player.Play(sign, side: SoundMix.Side((from - ear).X));

        private bool WasTold(int name) => Array.IndexOf(told, name) >= 0;

        private void Note(int name)
        {
            told[nextTold] = name;
            nextTold = (nextTold + 1) % told.Length;
        }

        // ---- the clock, the way home, a hint ----------------------------------------------------------------------------------------------------------

        private void FollowClock(SnapshotMessage newest)
        {
            bool isStart = lastTick < 0 && newest.Tick < StartTicks;
            if (isStart && newest.Tick > 0 || lastTick == 0 && newest.Tick > 0) player.Play(Sound.HornWave);
            int before = lastTick;
            if (before > 0)
            {
                bool rams = smithRams > Math.Max(before, newest.Tick - StartTicks) && smithRams <= newest.Tick;
                // After a gap in the connection the horn of a wave that is long on its way would only confuse.
                for (int tick = Math.Max(before + 1, newest.Tick - StartTicks); tick <= newest.Tick && !rams; tick++) rams = WaveSchedule.At(tick)?.Rams > 0;
                if (rams) player.Play(Sound.HornRams);
                if (before < MatchClock.OvertimeTick && newest.Tick >= MatchClock.OvertimeTick) player.Play(Sound.Overtime);
            }
            // They leave the snapshot when they leave, so it is noted before.
            smithRams = Math.Max(smithRams, Math.Max(newest.Smith?.BlueRams?.WaveTick ?? -1, newest.Smith?.RedRams?.WaveTick ?? -1));
        }

        private void FollowRecalls(int newestTick, MatchView match, IReadOnlyList<HeroPose> heroes, int me, MapPoint ear)
        {
            for (int i = 0; i < match.Told.Count; i++)
            {
                AnnouncementMessage said = match.Told[i];
                bool isStart = said.Kind == MatchEventKind.RecallStarted;
                if (!isStart && said.Kind != MatchEventKind.RecallEnded || said.Tick < newestTick - SoundBook.StaleTicks) continue;
                bool isMine = said.UnitId == me, isHome = !isStart && said.Amount == 1;
                // Where he stood. The own hero is at home already, and hears it there.
                MapPoint place = ear;
                if (!isMine && said.Place is Vec2 stood) place = MapPoint.From(stood);
                else if (!isMine && Interpolation.TryFind(heroes, said.UnitId, out HeroPose hero)) place = hero.Position;
                else if (!isMine) continue;
                if (!isStart) player.Stop(OwnerOf(said.UnitId));
                float metres = (place - ear).Length;
                player.Play(isStart ? Sound.Recall : isHome ? Sound.RecallHome : Sound.RecallBroken, 0, SoundMix.Gain(isMine ? 0f : SoundTable.OtherHero, metres), SoundMix.Side((place - ear).X),
                    SoundMix.Dullness(metres), isStart ? OwnerOf(said.UnitId) : SoundPlayer.Nobody);
            }
        }

        private static int OwnerOf(int heroId) => -heroId; // SoundBook's are above zero

        // The road that one of us chose for the rams. The other side sees it as well, but it is no hint for them.
        private void FollowPings(SnapshotMessage newest, Team mine)
        {
            for (int seat = 0; seat < pings.Length; seat++)
            {
                SmithLane? now = null;
                for (int i = 0; newest.Smith != null && i < newest.Smith.Claims.Count; i++)
                    if (newest.Smith.Claims[i].HeroId == EntityIds.FirstHero + seat) now = newest.Smith.Claims[i].Ping;
                if (now != null && now != pings[seat] && LineUp.TeamOf(seat) == mine) player.Play(Sound.Ping);
                pings[seat] = now;
            }
        }
    }
}
