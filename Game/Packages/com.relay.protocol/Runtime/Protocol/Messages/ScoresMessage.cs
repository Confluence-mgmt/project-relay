using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>What one hero did in the match, as far as the receiver may know it. Null is what he is not told.</summary>
    public readonly struct ScoreEntry
    {
        public ScoreEntry(int takedowns, int deaths, int assists, int? lastHits = null, FinalScore? final = null, IReadOnlyList<ItemId>? items = null)
        {
            Takedowns = takedowns;
            Deaths = deaths;
            Assists = assists;
            LastHits = lastHits;
            Final = final;
            Items = items?.ToArray() ?? BagSnapshot.Empty.Slots;
        }

        // Public, as every death is (rulings R92 and R115).
        public int Takedowns { get; }
        public int Deaths { get; }
        public int Assists { get; }

        /// <summary>Minions and camps whose last hit was his. During the match only of the own team.</summary>
        public int? LastHits { get; }

        /// <summary>
        /// By slot. Of the own team as they are, of the others as they were when the team last saw him alive: a purchase out of sight betrays nothing. When
        /// the match is over, as they are.
        /// </summary>
        public IReadOnlyList<ItemId> Items { get; }

        /// <summary>Only when the match is over.</summary>
        public FinalScore? Final { get; }
    }

    /// <summary>What nobody may know of the others before the end.</summary>
    public readonly struct FinalScore
    {
        public FinalScore(int level, int damage, int gold)
        {
            Level = level;
            Damage = damage;
            Gold = gold;
        }

        /// <summary>From 1 to <see cref="StatTable.MostLevel"/>.</summary>
        public int Level { get; }

        /// <summary>HP and shields he took from enemy heroes, an execute included.</summary>
        public int Damage { get; }

        /// <summary>Everything he earned.</summary>
        public int Gold { get; }
    }

    /// <summary>
    /// The table of all six (ruling R115). It holds everything again each time, on the reliable lane, so whoever reads the last one knows it all, also
    /// after he came back. The one that <see cref="IsFinal"/> comes once, just before the <see cref="FinishMessage"/>.
    /// </summary>
    public sealed class ScoresMessage : Message
    {
        private readonly ScoreEntry[] _seats;

        /// <param name="seats">Six, by seat.</param>
        /// <param name="isFinal">All of it, for everyone.</param>
        public ScoresMessage(IReadOnlyList<ScoreEntry> seats, bool isFinal)
        {
            _seats = (seats ?? throw new ArgumentNullException(nameof(seats))).ToArray();
            IsFinal = isFinal;
        }

        public override MessageType Type => MessageType.Scores;

        /// <summary>By seat.</summary>
        public IReadOnlyList<ScoreEntry> Seats => _seats;

        public bool IsFinal { get; }

        /// <summary>Of two that are not final.</summary>
        public bool IsSame(ScoresMessage other)
        {
            for (int i = 0; i < _seats.Length; i++)
            {
                ScoreEntry a = _seats[i], b = other._seats[i];
                if (a.Takedowns != b.Takedowns || a.Deaths != b.Deaths || a.Assists != b.Assists || a.LastHits != b.LastHits || !a.Items.SequenceEqual(b.Items)) return false;
            }
            return true;
        }

        internal override MessageRefusal Check()
        {
            if (_seats.Length != WorldState.SeatCount) return MessageRefusal.BadCount;
            foreach (var seat in _seats)
            {
                if (!IsCount(seat.Takedowns) || !IsCount(seat.Deaths) || !IsCount(seat.Assists) || !IsCount(seat.LastHits ?? 0)) return MessageRefusal.OutOfRange;
                if (seat.Items.Count != ItemTable.SlotCount) return MessageRefusal.BadCount;
                if (!BagSnapshot.AreItems(seat.Items)) return MessageRefusal.UnknownEnum;
                if (seat.Final is FinalScore f && (f.Level < 1 || f.Level > StatTable.MostLevel || f.Damage < 0 || f.Gold < 0)) return MessageRefusal.OutOfRange;
                if (seat.Final.HasValue != IsFinal || IsFinal && !seat.LastHits.HasValue) return MessageRefusal.Contradiction;
            }
            return MessageRefusal.None;
        }

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteBool(IsFinal);
            foreach (var seat in _seats)
            {
                writer.WriteU16((ushort)seat.Takedowns);
                writer.WriteU16((ushort)seat.Deaths);
                writer.WriteU16((ushort)seat.Assists);
                writer.WriteBool(seat.LastHits.HasValue);
                if (seat.LastHits is int lastHits) writer.WriteU16((ushort)lastHits);
                foreach (var item in seat.Items) writer.WriteU8((byte)item);
                if (!(seat.Final is FinalScore final)) continue;
                writer.WriteU8((byte)final.Level);
                writer.WriteI32(final.Damage);
                writer.WriteI32(final.Gold);
            }
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            bool isFinal = reader.ReadBool();
            var seats = new ScoreEntry[WorldState.SeatCount];
            for (int i = 0; i < seats.Length; i++)
            {
                int takedowns = reader.ReadU16(), deaths = reader.ReadU16(), assists = reader.ReadU16();
                int? lastHits = reader.ReadBool() ? reader.ReadU16() : (int?)null;
                var items = new ItemId[ItemTable.SlotCount];
                for (int slot = 0; slot < items.Length; slot++) items[slot] = (ItemId)reader.ReadU8();
                FinalScore? final = null;
                if (isFinal)
                {
                    int level = reader.ReadU8(), damage = reader.ReadI32(), gold = reader.ReadI32();
                    final = new FinalScore(level, damage, gold);
                }
                seats[i] = new ScoreEntry(takedowns, deaths, assists, lastHits, final, items);
            }
            message = new ScoresMessage(seats, isFinal);
            return MessageRefusal.None;
        }

        private static bool IsCount(int number) => number >= 0 && number <= ushort.MaxValue;
    }
}
