using System;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>A line that is only written again when its number changes. A frame that shows the same as the last one makes no new text.</summary>
    public sealed class KeptText
    {
        private long key = long.MinValue;
        private string text = "";

        /// <param name="number">All that the line depends on.</param>
        /// <param name="write">A lambda that uses nothing from outside. C# 9 makes anything else anew on every call, the name of a method too.</param>
        public string Of(long number, Func<long, string> write)
        {
            if (number == key) return text;
            key = number;
            return text = write(number);
        }

        public static KeptText[] Many(int count)
        {
            var kept = new KeptText[count];
            for (int i = 0; i < count; i++) kept[i] = new KeptText();
            return kept;
        }
    }

    /// <summary>The words of a whole match.</summary>
    public static class MatchText
    {
        public static string Clock(long tick)
        {
            long seconds = tick / Simulation.TicksPerSecond;
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        /// <summary>Whole seconds until a tick, rounded up. Never below 0.</summary>
        public static int SecondsUntil(int tick, double now) => Math.Max(0, (int)Math.Ceiling((tick - now) / Simulation.TicksPerSecond - 1e-6));

        /// <summary>What everybody calls it, from this player's side.</summary>
        public static string NameOf(int id, int ownHeroId)
        {
            if (EntityIds.IsHero(id)) return DuelText.NameOf(id, TeamOfHero(id), id == ownHeroId);
            if (EntityIds.IsMinion(id)) return "a minion";
            bool isOurs;
            if (EntityIds.IsCamp(id))
            {
                // West first, and the west is blue's.
                isOurs = id < EntityIds.FirstCamp + 3 == (TeamOfHero(ownHeroId) == Team.Blue);
                return $"{(isOurs ? "our" : "their")} {(CampKind)((id - EntityIds.FirstCamp) % 3 + 1)}";
            }
            if (!EntityIds.IsStructure(id)) return "somebody";
            // A core, then the upper and the lower gate. Blue first.
            isOurs = id < EntityIds.FirstStructure + 3 == (TeamOfHero(ownHeroId) == Team.Blue);
            string which = ((id - EntityIds.FirstStructure) % 3) switch { 0 => "core", 1 => "upper gate", _ => "lower gate" };
            return $"{(isOurs ? "our" : "their")} {which}";
        }

        /// <summary>The line for an announcement. Null for one that is shown in another way or not at all.</summary>
        public static string Of(AnnouncementMessage told, int ownHeroId)
        {
            string who = Start(NameOf(told.UnitId, ownHeroId));
            bool isMe = told.UnitId == ownHeroId;
            switch (told.Kind)
            {
                case MatchEventKind.HeroFell: return $"{who} {(isMe ? "have" : "has")} fallen, back in {SecondsUntil(told.Amount, told.Tick)} s";
                case MatchEventKind.RankReached: return $"{who} {(isMe ? "are" : "is")} rank {told.Amount} now";
                case MatchEventKind.Spawned: return EntityIds.IsMinion(told.UnitId) ? null : $"{who} {(isMe ? "are" : "is")} back";
                case MatchEventKind.CampWoke: return EntityIds.IsHero(told.OtherId) ? $"{Start(NameOf(told.OtherId, ownHeroId))} woke {NameOf(told.UnitId, ownHeroId)}" : null;
                case MatchEventKind.CampGaveUp: return $"{who} goes home. Nothing hurts it on the way";
                case MatchEventKind.OvertimeStarted: return "OVERTIME: hold the ring in the middle";
                case MatchEventKind.RingChanged: return told.Team is Team team ? $"{DuelText.NameOf(team)} holds the ring" : "Nobody holds the ring";
                // Gold is beside the own gold. The end has a panel of its own, slams have a circle, and healing is in the bar.
                default: return null;
            }
        }

        public static string Fallen(int structureId, int ownHeroId) => $"{Start(NameOf(structureId, ownHeroId))} has fallen";

        public static string Timer(CampTimerKind kind, int seconds) => kind switch
        {
            CampTimerKind.Standing => "there",
            CampTimerKind.Returns => $"{seconds / 60}:{seconds % 60:00}",
            CampTimerKind.Unknown => "?",
            _ => "-",
        };

        private static Team TeamOfHero(int id) => id < EntityIds.FirstHero + WorldState.SeatCount / 2 ? Team.Blue : Team.Red;

        private static string Start(string name) => char.ToUpperInvariant(name[0]) + name.Substring(1);
    }
}
