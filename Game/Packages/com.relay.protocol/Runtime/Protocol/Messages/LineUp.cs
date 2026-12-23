using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>Who gives the orders to a hero now.</summary>
    public enum SeatHolder : byte
    {
        Nobody = 0,
        Player = 1,
        Bot = 2,
    }

    /// <summary>One seat of a match, as everybody may know it.</summary>
    public readonly struct SeatEntry
    {
        /// <param name="hero">0 when nobody knows who it is.</param>
        /// <param name="name">Of the player, see <see cref="PlayerName"/>. Empty for anybody else.</param>
        public SeatEntry(HeroKind hero, SeatHolder holder = SeatHolder.Nobody, string name = "")
        {
            Hero = hero;
            Holder = holder;
            Name = name;
        }

        /// <summary>May be one that this game does not know: only its owner can say whether that is a problem, so the codec lets it through.</summary>
        public HeroKind Hero { get; }

        public SeatHolder Holder { get; }
        public string Name { get; }
    }

    /// <summary>
    /// Who is who: hero, player name and bot or not, for each of the six seats. Seats 0 to 2 are blue and 3 to 5 red. It is no secret, everybody sees it.
    /// </summary>
    public sealed class LineUp
    {
        private readonly SeatEntry[] _seats;

        /// <param name="seats">Six, by seat.</param>
        /// <param name="isPractice">The heroes have their ultimates from the start.</param>
        public LineUp(IReadOnlyList<SeatEntry> seats, bool isPractice)
        {
            _seats = (seats ?? throw new ArgumentNullException(nameof(seats))).ToArray();
            IsPractice = isPractice;
        }

        /// <summary>From someone who cannot say who the heroes are, such as a test with kits of its own.</summary>
        public static LineUp Unknown { get; } = new LineUp(Enumerable.Repeat(new SeatEntry(0), WorldState.SeatCount).ToArray(), false);

        /// <summary>By seat.</summary>
        public IReadOnlyList<SeatEntry> Seats => _seats;

        public bool IsPractice { get; }

        public static Team TeamOf(int seat) => seat < WorldState.SeatCount / 2 ? Team.Blue : Team.Red;

        /// <summary>One kit per seat. Null when there is a hero that this game does not know, and <paramref name="unknown"/> is its number.</summary>
        public IReadOnlyList<HeroDef>? Kits(out int unknown)
        {
            unknown = 0;
            var kits = new HeroDef[_seats.Length];
            for (int seat = 0; seat < kits.Length; seat++)
            {
                if (!(HeroKinds.DefOf(_seats[seat].Hero, IsPractice) is HeroDef kit))
                {
                    unknown = (int)_seats[seat].Hero;
                    return null;
                }
                kits[seat] = kit;
            }
            return kits;
        }

        public bool HasSameHeroes(LineUp other) => IsPractice == other.IsPractice && _seats.Select(s => s.Hero).SequenceEqual(other._seats.Select(s => s.Hero));

        public bool IsSame(LineUp other) => HasSameHeroes(other)
            && _seats.Select(s => (s.Holder, s.Name)).SequenceEqual(other._seats.Select(s => (s.Holder, s.Name)));

        internal MessageRefusal Check()
        {
            if (_seats.Length != WorldState.SeatCount) return MessageRefusal.BadCount;
            foreach (var seat in _seats)
            {
                if (seat.Holder > SeatHolder.Bot) return MessageRefusal.UnknownEnum;
                if (seat.Name == null || !PlayerName.IsFine(seat.Name)) return MessageRefusal.OutOfRange;
                if ((seat.Holder == SeatHolder.Player) == (seat.Name.Length == 0)) return MessageRefusal.Contradiction;
            }
            return MessageRefusal.None;
        }

        internal void Write(ref WireWriter writer)
        {
            writer.WriteBool(IsPractice);
            foreach (var seat in _seats)
            {
                writer.WriteU8((byte)seat.Hero);
                writer.WriteU8((byte)seat.Holder);
                PlayerName.Write(ref writer, seat.Name);
            }
        }

        internal static LineUp Read(ref WireReader reader)
        {
            bool isPractice = reader.ReadBool();
            var seats = new SeatEntry[WorldState.SeatCount];
            for (int i = 0; i < seats.Length; i++)
            {
                var hero = (HeroKind)reader.ReadU8();
                var holder = (SeatHolder)reader.ReadU8();
                seats[i] = new SeatEntry(hero, holder, PlayerName.Read(ref reader));
            }
            return new LineUp(seats, isPractice);
        }
    }

    /// <summary>
    /// What a player may be called. It comes from a stranger and is drawn on the screens of all others, so nothing in it may act as markup, break a line
    /// or turn the writing round. The rule is a list of numbers, because what counts as a letter is not the same in every .NET.
    /// </summary>
    public static class PlayerName
    {
        public const int MaxLength = 16;
        private const int MaxBytes = 3 * MaxLength, MaxMarks = 2;

        // Letters by their number, but nothing is drawn for them, or only a gap: a name of these would be empty to the eye.
        private const string Invisible = "\u061C\u115F\u1160\u1680\u17B4\u17B5\u180B\u180C\u180D\u180E\u180F\u2800\u3164\uFFA0";

        /// <summary>The nearest name that is allowed. May be empty.</summary>
        public static string Clean(string? wanted)
        {
            var clean = new StringBuilder();
            int marks = 0;
            foreach (char c in wanted ?? "")
            {
                bool isSpace = c == ' ' || c == '\t' || c == '\n' || c == '\r' || c == '\u00A0', isMark = CombiningMarks.Has(c);
                bool isAtStart = clean.Length == 0 || clean[clean.Length - 1] == ' ';
                if (isSpace ? isAtStart : !IsAllowed(c)) continue;
                // A mark needs a letter to stand on, and Thai puts two on one. More of them only climb over the line above.
                if (isMark && (isAtStart || marks == MaxMarks)) continue;
                if (clean.Length == MaxLength) break;
                marks = isMark ? marks + 1 : 0;
                clean.Append(isSpace ? ' ' : c);
            }
            return clean.ToString().TrimEnd(' ');
        }

        public static bool IsFine(string name) => name.Length <= MaxLength && Clean(name) == name;

        internal static void Write(ref WireWriter writer, string name) => writer.WriteBlock(Encoding.UTF8.GetBytes(name), MaxBytes);

        internal static string Read(ref WireReader reader) => Encoding.UTF8.GetString(reader.ReadBlock(MaxBytes).ToArray());

        private static bool IsAllowed(char c) =>
            c > ' ' && c != '<' && c != '>' && !(c >= '\u007F' && c <= '\u00A0') && c != '\u00AD'
            && !(c >= '\u0300' && c <= '\u036F') // marks that pile up on the letter before
            && !(c >= '\u2000' && c <= '\u200F') && !(c >= '\u2028' && c <= '\u202F') && !(c >= '\u205F' && c <= '\u206F') && c != '\u3000'
            && !(c >= '\uD800' && c <= '\uF8FF') && !(c >= '\uFE00' && c <= '\uFE0F') && c != '\uFEFF' && c < '\uFFF0' && Invisible.IndexOf(c) < 0;
    }
}
