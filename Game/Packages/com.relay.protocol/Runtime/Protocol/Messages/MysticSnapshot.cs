using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>A beacon that this player sees (<see cref="Beacon"/>).</summary>
    public readonly struct BeaconSnapshot
    {
        public BeaconSnapshot(Team team, bool isMine, Vec2 place, int riseTick, int endTick)
        {
            Team = team;
            IsMine = isMine;
            Place = place;
            RiseTick = riseTick;
            EndTick = endTick;
        }

        public Team Team { get; }

        /// <summary>It is this player's own: only he can jump to it. Of others it does not say whose they are.</summary>
        public bool IsMine { get; }

        public Vec2 Place { get; }

        /// <summary>Up to and with this tick it is only announced.</summary>
        public int RiseTick { get; }

        /// <summary>The first tick without it, unless it is used or its owner dies sooner.</summary>
        public int EndTick { get; }

        public bool IsUp(int tick) => tick > RiseTick && tick < EndTick;

        internal MessageRefusal Check(int tick) => Team < Team.Blue || Team > Team.Red ? MessageRefusal.UnknownEnum
            : Crossroads.Contains(Place) && RiseTick >= 0 && EndTick > RiseTick && EndTick > tick ? MessageRefusal.None : MessageRefusal.OutOfRange;

        internal void Write(ref WireWriter writer)
        {
            writer.WriteU8((byte)Team);
            writer.WriteBool(IsMine);
            OwnSnapshot.Write(ref writer, Place);
            writer.WriteI32(RiseTick);
            writer.WriteI32(EndTick);
        }

        internal static MessageRefusal Read(ref WireReader reader, out BeaconSnapshot beacon)
        {
            var team = (Team)reader.ReadU8();
            byte isMine = reader.ReadU8();
            beacon = new BeaconSnapshot(team, isMine == 1, OwnSnapshot.ReadVec2(ref reader), reader.ReadI32(), reader.ReadI32());
            return isMine > 1 ? MessageRefusal.UnknownEnum : MessageRefusal.None;
        }
    }

    /// <summary>A field that beats and that this player sees (<see cref="Resonance"/>). Its size and rhythm are in it, so that nobody has to know whose it is.</summary>
    public readonly struct ResonanceSnapshot
    {
        public ResonanceSnapshot(Team team, Vec2 place, int radiusMm, int startTick, int everyTicks, int endTick)
        {
            Team = team;
            Place = place;
            RadiusMm = radiusMm;
            StartTick = startTick;
            EveryTicks = everyTicks;
            EndTick = endTick;
        }

        public Team Team { get; }
        public Vec2 Place { get; }
        public int RadiusMm { get; }

        /// <summary>Up to and with this tick it is only announced. The first beat comes <see cref="EveryTicks"/> later.</summary>
        public int StartTick { get; }

        public int EveryTicks { get; }

        /// <summary>The first tick after its last beat.</summary>
        public int EndTick { get; }

        internal MessageRefusal Check(int tick) => Team < Team.Blue || Team > Team.Red ? MessageRefusal.UnknownEnum
            : Crossroads.Contains(Place) && RadiusMm >= 1 && RadiusMm <= ResonanceDef.MostRadiusMm && StartTick >= 0 && EveryTicks >= 1 && EndTick > StartTick && EndTick > tick
                ? MessageRefusal.None : MessageRefusal.OutOfRange;

        internal void Write(ref WireWriter writer)
        {
            writer.WriteU8((byte)Team);
            OwnSnapshot.Write(ref writer, Place);
            writer.WriteI32(RadiusMm);
            writer.WriteI32(StartTick);
            writer.WriteI32(EveryTicks);
            writer.WriteI32(EndTick);
        }

        internal static ResonanceSnapshot Read(ref WireReader reader) =>
            new ResonanceSnapshot((Team)reader.ReadU8(), OwnSnapshot.ReadVec2(ref reader), reader.ReadI32(), reader.ReadI32(), reader.ReadI32(), reader.ReadI32());
    }

    /// <summary>What Miras have laid on the ground, as far as one player sees it. All of it in every snapshot, in a delta too: mostly there is nothing.</summary>
    public sealed class MysticSnapshot
    {
        /// <summary>One for each hero: each has a cooldown far longer than it lasts.</summary>
        public const int Most = WorldState.SeatCount;

        public static readonly MysticSnapshot None = new MysticSnapshot(Array.Empty<BeaconSnapshot>(), Array.Empty<ResonanceSnapshot>());

        public MysticSnapshot(IReadOnlyList<BeaconSnapshot> beacons, IReadOnlyList<ResonanceSnapshot> resonances)
        {
            Beacons = beacons.ToArray();
            Resonances = resonances.ToArray();
        }

        public IReadOnlyList<BeaconSnapshot> Beacons { get; }
        public IReadOnlyList<ResonanceSnapshot> Resonances { get; }

        /// <summary>The own beacon, when he can jump to it now.</summary>
        /// <param name="isRaising">Or as soon as he is free: the cast that sets it up still holds him (<see cref="Beacons.Counts"/>).</param>
        public BeaconSnapshot? Mine(int tick, bool isRaising = false)
        {
            // Asked on every frame, and foreach over an interface makes a new object each time.
            for (int i = 0; i < Beacons.Count; i++)
                if (Beacons[i].IsMine && Relay.Sim.Beacons.Counts(tick, Beacons[i].RiseTick, Beacons[i].EndTick, isRaising)) return Beacons[i];
            return null;
        }

        /// <summary>Of what a player sees.</summary>
        /// <param name="heroId">His own hero.</param>
        public static MysticSnapshot From(WorldState world, int heroId, Predicate<Beacon> seesBeacon, Predicate<Resonance> seesField)
        {
            if (world.Beacons.Length + world.Resonances.Length == 0) return None;
            return new MysticSnapshot(
                world.Beacons.Where(b => seesBeacon(b)).Take(Most).Select(b => new BeaconSnapshot(b.Team, b.OwnerId == heroId, b.Place, b.RiseTick, b.EndTick)).ToArray(),
                world.Resonances.Where(f => seesField(f)).Take(Most).Select(f => new ResonanceSnapshot(f.Team, f.Place, f.RadiusMm, f.StartTick, f.EveryTicks, f.EndTick)).ToArray());
        }

        internal MessageRefusal Check(int tick)
        {
            if (Beacons.Count > Most || Resonances.Count > Most) return MessageRefusal.BadCount;
            foreach (var beacon in Beacons)
                if (beacon.Check(tick) is MessageRefusal bad && bad != MessageRefusal.None) return bad;
            foreach (var field in Resonances)
                if (field.Check(tick) is MessageRefusal bad && bad != MessageRefusal.None) return bad;
            return MessageRefusal.None;
        }

        /// <summary>Both counts in one byte.</summary>
        internal void Write(ref WireWriter writer)
        {
            writer.WriteU8((byte)(Beacons.Count << 4 | Resonances.Count));
            foreach (var beacon in Beacons) beacon.Write(ref writer);
            foreach (var field in Resonances) field.Write(ref writer);
        }

        internal static MessageRefusal Read(ref WireReader reader, out MysticSnapshot mystic)
        {
            mystic = None;
            byte counts = reader.ReadU8();
            if (counts == 0) return MessageRefusal.None;
            var beacons = new BeaconSnapshot[counts >> 4];
            var fields = new ResonanceSnapshot[counts & 15];
            if (beacons.Length > Most || fields.Length > Most) return MessageRefusal.BadCount;
            for (int i = 0; i < beacons.Length; i++)
                if (BeaconSnapshot.Read(ref reader, out beacons[i]) is MessageRefusal bad && bad != MessageRefusal.None) return bad;
            for (int i = 0; i < fields.Length; i++) fields[i] = ResonanceSnapshot.Read(ref reader);
            mystic = new MysticSnapshot(beacons, fields);
            return MessageRefusal.None;
        }
    }
}
