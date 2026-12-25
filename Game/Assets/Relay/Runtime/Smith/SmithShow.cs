using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>A wave of the Smith in the air: his strike, or what a block throws back.</summary>
    public readonly struct SmithWave
    {
        internal SmithWave(MapPoint from, MapPoint way, int leftOn, float metres, ShotDef shot, Team? team)
        {
            From = from;
            Way = way;
            LeftOn = leftOn;
            Metres = metres;
            this.shot = shot;
            Team = team;
        }

        private readonly ShotDef shot;

        public MapPoint From { get; }

        /// <summary>Length 1.</summary>
        public MapPoint Way { get; }

        public int LeftOn { get; }

        /// <summary>How far it gets.</summary>
        public float Metres { get; }

        /// <summary>Of whoever threw it back. Null for his own strike, which meets anybody.</summary>
        public Team? Team { get; }

        public float Wide => shot.WidthMm / 1000f;

        /// <summary>How far it is now.</summary>
        public float At(double now) => (float)System.Math.Max(0, System.Math.Min(Metres, (now - LeftOn) * shot.SpeedMmPerSec / 1000f / Simulation.TicksPerSecond));

        public bool IsOver(double now) => At(now) >= Metres;

        internal SmithWave EndedAt(double now) => new SmithWave(From, Way, LeftOn, At(now), shot, Team);
    }

    /// <summary>
    /// The Smith as he is to be shown. How he is comes from every snapshot, so whoever has just come sees the same. Only what moves in between comes from
    /// what he does: how far a strike is, whether its line still turns, and the waves.
    /// </summary>
    public sealed class SmithShow
    {
        private const int SlamTicks = 9;

        private int windupFrom = -1, lockedOn = -1, leftOn = -1000;
        private MapPoint looks = new MapPoint(0f, -1f);
        private bool hasLooked;

        /// <summary>Null while he is away and none of his rams are to come.</summary>
        public SmithSnapshot Now { get; private set; }

        public bool IsHere => Now != null && Now.IsHere;
        public bool IsKneeling => Now != null && Now.IsKneeling;

        /// <summary>Which way he faces, with length 1.</summary>
        public MapPoint Looks => looks;

        /// <summary>Where the next strike goes. Null when none is on its way.</summary>
        public MapPoint? Aim { get; private set; }

        /// <summary>The line turns no more.</summary>
        public bool IsLocked { get; private set; }

        /// <summary>From 0 to 1, when the wave leaves. Who came in the middle of it sees the whole line at once.</summary>
        public float Windup { get; private set; }

        /// <summary>1 when the hammer has just come down, then less. 0 for the rest of the time.</summary>
        public float Slam { get; private set; }

        public SmithWave? Strike { get; private set; }
        public SmithWave? Return { get; private set; }

        /// <summary>The tick on which he comes. Null when that is not near.</summary>
        public int? ComesOn { get; private set; }

        /// <summary>The tick on which he goes, when nobody claims him.</summary>
        public int? GoesOn { get; private set; }

        /// <summary>For the next match.</summary>
        public void Forget()
        {
            Now = null;
            (windupFrom, lockedOn, leftOn) = (-1, -1, -1000);
            looks = new MapPoint(0f, -1f);
            hasLooked = IsLocked = false;
            Aim = null;
            Strike = Return = null;
            ComesOn = GoesOn = null;
            Windup = Slam = 0f;
        }

        /// <param name="freeWay">How far a shot gets from a place, see <see cref="CastBook.FreeWay"/>.</param>
        /// <param name="team">Of the hero in it.</param>
        public void Hear(SmithEventMessage said, System.Func<MapPoint, MapPoint, int, float> freeWay, Team? team)
        {
            switch (said.Kind)
            {
                case SmithEventKind.Warned: ComesOn = said.Tick + SmithClock.WarnTicks; break;
                case SmithEventKind.Spawned: (ComesOn, GoesOn) = (null, said.Tick + SmithClock.StayTicks); break;
                case SmithEventKind.WindupStarted: (windupFrom, lockedOn) = (said.Tick, -1); break;
                case SmithEventKind.AimLocked: lockedOn = said.Tick; break;
                case SmithEventKind.WaveLeft:
                    leftOn = said.Tick;
                    Strike = Wave(said, SmithWaves.Strike, null);
                    break;
                case SmithEventKind.ReturnLeft: Return = Wave(said, SmithWaves.Return, team); break;
                case SmithEventKind.SealBroken: Stop(said.Tick); break;
            }

            SmithWave Wave(SmithEventMessage left, ShotDef shot, Team? of)
            {
                MapPoint from = MapPoint.From(left.Place.Value), way = MapPoint.From(left.Direction.Value).Normalized();
                return new SmithWave(from, way, left.Tick, freeWay(from, way, shot.RangeMm), shot, of);
            }
        }

        /// <summary>His strike is over with the first one it meets. The return goes through everybody.</summary>
        public void Hear(CombatEventMessage happened)
        {
            if (happened.SourceId == EntityIds.Smith && (happened.Kind == SimEventKind.Damage || happened.Kind == SimEventKind.ShieldDamaged || happened.Kind == SimEventKind.Blocked)) Stop(happened.Tick);
        }

        private void Stop(int tick)
        {
            if (Strike is SmithWave wave && tick >= wave.LeftOn) Strike = wave.EndedAt(tick);
        }

        /// <summary>On every frame, after what he did.</summary>
        /// <param name="now">The server's tick, for what moves.</param>
        public void Read(SnapshotMessage newest, double now)
        {
            bool wasHere = IsHere; // read now: what it says is written over some day
            Now = newest?.Smith;
            if (Strike?.IsOver(now) == true) Strike = null;
            if (Return?.IsOver(now) == true) Return = null;
            if (newest == null) return;

            // Whoever came late heard neither the warning nor him coming.
            if (!hasLooked && newest.Match != null) ComesOn = Next(newest.Tick, SmithClock.WarnTicks);
            hasLooked = true;
            if (IsHere && GoesOn == null)
                for (int age = 0; age < SmithClock.StayTicks && GoesOn == null; age++)
                    if (newest.Tick >= age && SmithClock.IsSpawn(newest.Tick - age)) GoesOn = newest.Tick - age + SmithClock.StayTicks;
            if (IsHere || ComesOn <= newest.Tick) ComesOn = null;
            if (!IsHere)
            {
                GoesOn = null;
                if (wasHere) (windupFrom, lockedOn) = (-1, -1);
            }

            Aim = Now?.Aim is Vec2 aim ? MapPoint.From(aim).Normalized() : (MapPoint?)null;
            if (Aim is MapPoint way) looks = way;
            // The line of a strike before this one says nothing about it.
            bool isKnown = windupFrom >= 0 && now < windupFrom + SmithClock.WindupTicks + 6;
            IsLocked = Aim != null && isKnown && lockedOn >= windupFrom;
            Windup = Aim == null ? 0f : !isKnown ? 1f : Part(now - windupFrom, SmithClock.WindupTicks);
            Slam = 1f - Part(now - leftOn, SlamTicks);
        }

        /// <summary>How far this claim is, from 0 to 1.</summary>
        public static float Done(in SmithClaimSnapshot claim, double now) => Part(now - claim.StartTick, SmithClock.ClaimTicks);

        public SmithClaimSnapshot? ClaimOf(int heroId)
        {
            if (Now != null)
                for (int i = 0; i < Now.Claims.Count; i++) if (Now.Claims[i].HeroId == heroId) return Now.Claims[i];
            return null;
        }

        public static bool IsInReach(MapPoint place) => place.Length <= SmithState.ClaimReachMm / 1000f;

        private static float Part(double ticks, int all) => ticks <= 0 ? 0f : ticks >= all ? 1f : (float)(ticks / all);

        private static int? Next(int tick, int within)
        {
            for (int on = tick; on <= tick + within; on++) if (SmithClock.IsSpawn(on)) return on;
            return null;
        }
    }
}
