using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game.TestKit
{
    /// <summary>
    /// Stands in for a server: the client's end of a connection, and the words to answer with. Everything goes through the real
    /// codec, so a test cannot say anything that the real server could not.
    /// </summary>
    public sealed class FakeServer : IChannel
    {
        public const ulong MatchId = 1;

        private readonly Queue<ChannelMessage> toClient = new Queue<ChannelMessage>();
        private readonly byte[] buffer = new byte[MessageCodec.MaxMessageBytes];
        private int lastEvent, lastAnnouncement, lastSmithEvent;
        private SnapshotMessage lastFull;

        public ChannelState State { get; private set; } = ChannelState.Open;
        public ChannelCloseReason CloseReason { get; private set; }

        /// <summary>What the client said when it came. Null before that.</summary>
        public JoinMessage Joined { get; private set; }

        /// <summary>Every different order the client has sent, oldest first.</summary>
        public List<CommandIntent> Orders { get; } = new List<CommandIntent>();

        /// <summary>Six Jinwoos that nobody plays, unless a test says who is who.</summary>
        public void GiveSeat(int seat, LineUp lineUp = null) => Tell(new SeatMessage(seat, lineUp ?? new LineUp(Enumerable.Repeat(new SeatEntry(HeroKind.Jinwoo), WorldState.SeatCount).ToArray(), true)));

        /// <summary>Somebody came or left.</summary>
        public void Change(LineUp lineUp) => Tell(new LineUpMessage(lineUp));

        /// <summary>Jinwoo, Braum and Kite in both teams. Seat 0 is played by Jo and all others by bots, unless a test says otherwise.</summary>
        public static LineUp Three(params (int Seat, SeatHolder Holder, string Name)[] others)
        {
            var seats = Enumerable.Range(0, WorldState.SeatCount).Select(i => new SeatEntry((HeroKind)(i % 3 + 1), i == 0 ? SeatHolder.Player : SeatHolder.Bot, i == 0 ? "Jo" : "")).ToArray();
            foreach (var (seat, holder, name) in others) seats[seat] = new SeatEntry(seats[seat].Hero, holder, name);
            return new LineUp(seats, true);
        }

        public void Refuse(JoinRefusal why)
        {
            Tell(new JoinRefusedMessage(why));
            Hang();
        }

        /// <summary>What the player is told about his own hero from now on. As it is at the start, until a test sets it.</summary>
        public OwnSnapshot Mine { get; set; } = Own();

        /// <summary>The units, gold and all else of a whole match from now on. Null, as it is until a test sets it: a duel.</summary>
        public MatchSnapshot Match { get; set; }

        /// <summary>The beacons and fields that the player sees from now on.</summary>
        public MysticSnapshot Mystic { get; set; } = MysticSnapshot.None;

        /// <summary>The Smith, and the walls that this player sees, from now on.</summary>
        public SmithSnapshot Smith { get; set; }

        public RampartSnapshot[] Ramparts { get; set; } = Array.Empty<RampartSnapshot>();

        /// <summary>The strips on the ground of every snapshot from now on.</summary>
        public StripSnapshot[] Strips { get; set; } = Array.Empty<StripSnapshot>();

        /// <summary>Something the Smith did.</summary>
        public void Smithed(int tick, SmithEventKind kind, int hero = EntityIds.None, Team? team = null, Vec2? place = null, Vec2? way = null, ClaimBreak why = ClaimBreak.None, SmithLane? lane = null) =>
            Tell(new SmithEventMessage(tick, ++lastSmithEvent, kind, hero, team, place, way is Vec2 to ? Way(to) : (Vec2?)null, why, lane));

        /// <summary>As the rules write a direction.</summary>
        public static Vec2 Way(Vec2 to)
        {
            Direction way = Direction.From(to);
            return new Vec2(way.X, way.Y);
        }

        /// <summary>A full snapshot.</summary>
        public void Show(int tick, params HeroSnapshot[] heroes) => Tell(lastFull = new SnapshotMessage(tick, Orders.Count, heroes, Mine, Match, Ramparts, Smith, Strips, mystic: Mystic));

        /// <summary>The same as only what is different from the last full one, which is what the real server sends most of the time.</summary>
        public void ShowChanges(int tick, params HeroSnapshot[] heroes) => Tell(new SnapshotMessage(tick, Orders.Count, heroes, Mine, Match, Ramparts, Smith, Strips, mystic: Mystic).DeltaFrom(lastFull));

        public void RefuseOrder(int sequence, OrderRefusal why) => Tell(new OrderRefusedMessage(sequence, why));

        public void Happen(int tick, int castId, int source, int target, SimEventKind kind, int amount = 0, bool isLethal = false) =>
            Tell(new CombatEventMessage(tick, ++lastEvent, castId, source, target, kind, amount, isLethal ? SimEventFlags.Lethal : SimEventFlags.None));

        public void Announce(int tick, MatchEventKind kind, int unit, int other = 0, int amount = 0, Team? team = null) =>
            Tell(new AnnouncementMessage(tick, ++lastAnnouncement, kind, unit, other, team, null, amount));

        /// <summary>What a match tells: all gates and cores, which are always shown, and whoever else a test puts there.</summary>
        /// <param name="others">Lowest id first. One with the id of a structure takes its place.</param>
        public static MatchSnapshot Units(int gold = 0, IReadOnlyList<CampTimerSnapshot> timers = null, IReadOnlyList<HeroReturn> returns = null, params UnitSnapshot[] others)
        {
            var units = Relay.Content.MatchMaps.FullCrossroads.Map.Field.Structures
                .Select((s, i) => new UnitSnapshot(EntityIds.FirstStructure + i, s.Kind, s.Team, s.Place, Direction.From(new Vec2(1, 0)), LaneNumbers.Of(s.Kind).MaxHp))
                .Where(s => others.All(o => o.Id != s.Id)).Concat(others).OrderBy(u => u.Id).ToArray();
            return new MatchSnapshot(gold, new MatchPhase(MatchStatus.Playing), timers ?? Array.Empty<CampTimerSnapshot>(), returns ?? Array.Empty<HeroReturn>(), units);
        }

        public static UnitSnapshot Minion(int id, Team team, int x, int y, UnitKind kind = UnitKind.MeleeMinion, int? hp = null, UnitAttack? attack = null) =>
            new UnitSnapshot(id, kind, team, new Vec2(x, y), Direction.From(new Vec2(team == Team.Blue ? 1 : -1, 0)), hp ?? LaneNumbers.Of(kind).MaxHp, attack);

        public static UnitSnapshot Camp(int id, int x, int y, CampMode mode = CampMode.Calm, int? hp = null, UnitAttack? attack = null, int faceX = 1)
        {
            var kind = (CampKind)((id - EntityIds.FirstCamp) % 3 + 1);
            return new UnitSnapshot(id, UnitKind.Camp, null, new Vec2(x, y), Direction.From(new Vec2(faceX, 0)), hp ?? CampNumbers.Of(kind).MaxHp, attack, kind, mode);
        }

        /// <summary>The table of all six.</summary>
        public void Score(bool isFinal, params ScoreEntry[] seats) => Tell(new ScoresMessage(seats, isFinal));

        public void Finish(MatchOutcome outcome, int tick, FinishReason why = FinishReason.HeroDefeated) => Tell(new FinishMessage(MatchId, outcome, why, tick, 1));

        /// <summary>The server closes the connection.</summary>
        public void Hang()
        {
            State = ChannelState.Closed;
            CloseReason = ChannelCloseReason.Remote;
        }

        /// <summary>A full snapshot of just these.</summary>
        public static SnapshotMessage View(int tick, params HeroSnapshot[] heroes) => new SnapshotMessage(tick, 0, heroes, Own());

        /// <summary>What a player is told about his own hero.</summary>
        /// <param name="change">Null: everything as at the start of a practice match.</param>
        public static OwnSnapshot Own(Action<HeroState> change = null)
        {
            HeroState hero = new WorldState(1, Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray()).Heroes[0];
            change?.Invoke(hero);
            return OwnSnapshot.From(hero, 1, hero.OrderTargetId);
        }

        /// <summary>All six, at their starts or where they are put. The ids go from 1 to 6, and 1 to 3 are blue.</summary>
        public static HeroSnapshot[] Six(params HeroSnapshot[] moved) =>
            Enumerable.Range(1, WorldState.SeatCount)
                .Select(id => moved.Any(m => m.EntityId == id) ? moved.First(m => m.EntityId == id) : Hero(id, id <= 3 ? -68_000 : 68_000, id * 1_000))
                .ToArray();

        public static HeroSnapshot Hero(int id, int x, int y, int hp = 1_200, int faceX = 1, int faceY = 0, WindupSnapshot? windup = null, int? recall = null, bool isBlocking = false) =>
            new HeroSnapshot(id, id <= 3 ? Team.Blue : Team.Red, new Vec2(x, y), Direction.From(new Vec2(faceX, faceY)), hp, 1_200, windup, recallStartTick: recall, isBlocking: isBlocking);

        void IChannel.Poll(long nowMs) { }

        ChannelSendResult IChannel.Send(ChannelLane lane, ReadOnlySpan<byte> message)
        {
            var refusal = MessageCodec.Decode(message, MessageSender.Client, out var decoded);
            if (refusal != MessageRefusal.None) throw new InvalidOperationException($"The client sent nonsense: {refusal}.");
            if (decoded is JoinMessage join) Joined = join;
            if (decoded is CommandMessage packet)
                foreach (var order in packet.Commands)
                    if (Orders.All(o => o.Sequence != order.Sequence)) Orders.Add(order);
            return ChannelSendResult.Accepted;
        }

        bool IChannel.TryReceive(out ChannelMessage message) => toClient.TryDequeue(out message);

        void IChannel.Close()
        {
            State = ChannelState.Closed;
            CloseReason = ChannelCloseReason.Local;
        }

        void IDisposable.Dispose() => ((IChannel)this).Close();

        private void Tell(Message message)
        {
            var refusal = MessageCodec.Encode(message, buffer, out int length);
            if (refusal != MessageRefusal.None) throw new InvalidOperationException($"The test made a wrong message: {refusal}.");
            toClient.Enqueue(new ChannelMessage(ChannelLane.Reliable, buffer.AsSpan(0, length).ToArray()));
        }
    }
}
