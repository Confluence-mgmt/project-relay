using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// What the server told this player about the match, ready to write down: the clock, the own gold and rank, what the team knows of the camps,
    /// who is back when, and the news in the order they came. Gold and ranks come from snapshots and never from adding up the news.
    /// </summary>
    public sealed class MatchPanel
    {
        public const int MostNews = 6;
        public const float NewsSeconds = 7f, GainSeconds = 1.6f;

        private readonly List<(string Text, double At)> news = new List<(string, double)>();
        private readonly List<int> fallen = new List<int>();
        private bool hasSeenStructures;
        private MatchSnapshot match;
        private double now;
        private double gainAt = -100;
        private int nextRankFor = -1;

        /// <summary>False in a duel, and before the first snapshot. Then nothing else here means anything.</summary>
        public bool IsMatch => match != null;

        public int Tick { get; private set; }
        public int Gold => match.Gold;
        public int Rank { get; private set; }

        /// <summary>All the gold that the next rank takes. 0 when there is none above.</summary>
        public int NextRankGold { get; private set; }

        /// <summary>How far it is to the next rank, from 0 to 1.</summary>
        public float RankPart { get; private set; }

        public MatchPhase Phase => match.Phase;

        /// <summary>What is known of all six.</summary>
        public MatchScores Scores { get; } = new MatchScores();

        /// <summary>By the numbers of the camps: 0 to 2 in the west, then the east.</summary>
        public IReadOnlyList<CampTimerSnapshot> Timers => match.Timers;

        /// <summary>Everybody who is dead, of both teams.</summary>
        public IReadOnlyList<HeroReturn> Returns => match.Returns;

        /// <summary>The seconds until this hero is back. 0 while he lives.</summary>
        public int BackIn(int heroId)
        {
            for (int i = 0; i < match.Returns.Count; i++)
                if (match.Returns[i].HeroId == heroId) return SecondsUntil(match.Returns[i].Tick);
            return 0;
        }

        /// <summary>The seconds until the own hero is back. Null while it lives.</summary>
        public int? OwnReturn { get; private set; }

        /// <summary>The last gold for something that died, while it is shown. 0 when there is none.</summary>
        public int Gain { get; private set; }

        /// <summary>Oldest first.</summary>
        public IReadOnlyList<(string Text, double At)> News => news;

        /// <summary>The structures that have fallen, by their ids, in the order they did.</summary>
        public IReadOnlyList<int> Fallen => fallen;

        /// <summary>Gates of this team that still stand.</summary>
        public int GatesOf(Team team)
        {
            int standing = 0;
            for (int i = 0; i < match.Units.Count; i++)
                if (match.Units[i].Kind == UnitKind.Gate && match.Units[i].Team == team && match.Units[i].Hp > 0) standing++;
            return standing;
        }

        /// <summary>Nothing hurts a core before one of its gates has fallen (SPEC section 07).</summary>
        public static bool IsClosed(MatchSnapshot match, in UnitPose unit)
        {
            if (unit.Kind != UnitKind.Core) return false;
            for (int i = 0; i < match.Units.Count; i++)
                if (match.Units[i].Kind == UnitKind.Gate && match.Units[i].Team == unit.Team && match.Units[i].Hp == 0) return false;
            return true;
        }

        public int SecondsUntil(int tick) => MatchText.SecondsUntil(tick, now);

        /// <summary>For the next match.</summary>
        public void Forget()
        {
            news.Clear();
            fallen.Clear();
            match = null;
            hasSeenStructures = false;
            Gain = 0;
            gainAt = -100;
            nextRankFor = -1;
            OwnReturn = null;
            Scores.Forget();
        }

        /// <summary>Tell it every announcement once, in order.</summary>
        public void Hear(AnnouncementMessage told, int ownHeroId, double seconds, WhoIsWho names = null)
        {
            if (told.Kind == MatchEventKind.GoldEarned)
            {
                // What comes at once is one number.
                Gain = seconds - gainAt < GainSeconds / 2 ? Gain + told.Amount : told.Amount;
                gainAt = seconds;
                return;
            }
            if (MatchText.Of(told, ownHeroId, names) is string line) Add(line, seconds);
        }

        /// <summary>Call it every frame, after the announcements.</summary>
        /// <param name="tick">The server's time by now, for everything that counts down.</param>
        /// <param name="seconds">Of the window, for how long something is shown.</param>
        public void Read(SnapshotMessage newest, int ownHeroId, double tick, double seconds)
        {
            match = newest?.Match;
            now = tick;
            while (news.Count > 0 && seconds - news[0].At > NewsSeconds) news.RemoveAt(0);
            if (seconds - gainAt > GainSeconds) Gain = 0;
            if (match == null) return;

            Tick = newest.Tick;
            Rank = Interpolation.TryFind(newest, ownHeroId, out var own) ? own.Rank : Rank;
            if (nextRankFor != match.Gold)
            {
                nextRankFor = match.Gold;
                int rank = RankRules.RankOf(match.Gold), from = GoldOf(rank);
                NextRankGold = rank == RankRules.MaxRank ? 0 : GoldOf(rank + 1);
                RankPart = NextRankGold == 0 ? 1f : (float)(match.Gold - from) / (NextRankGold - from);
            }
            OwnReturn = null;
            for (int i = 0; i < match.Returns.Count; i++)
                if (match.Returns[i].HeroId == ownHeroId) OwnReturn = SecondsUntil(match.Returns[i].Tick);

            for (int i = 0; i < match.Units.Count; i++)
            {
                if (!EntityIds.IsStructure(match.Units[i].Id) || match.Units[i].Hp > 0 || fallen.Contains(match.Units[i].Id)) continue;
                fallen.Add(match.Units[i].Id);
                // Whoever joins later is not told of what is long over.
                if (hasSeenStructures) Add(MatchText.Fallen(match.Units[i].Id, ownHeroId), seconds);
            }
            hasSeenStructures = true;
        }

        /// <summary>Something that is no announcement of the rules: a player who left or came.</summary>
        public void Tell(string line, double seconds) => Add(line, seconds);

        private void Add(string line, double seconds)
        {
            if (news.Count == MostNews) news.RemoveAt(0);
            news.Add((line, seconds));
        }

        // The rules say the rank for an amount of gold, so the least amount for this one is looked for.
        private static int GoldOf(int rank)
        {
            int low = -1, high = MatchSnapshot.MaxNumber;
            while (high - low > 1)
            {
                int middle = low + (high - low) / 2;
                if (RankRules.RankOf(middle) >= rank) high = middle;
                else low = middle;
            }
            return high;
        }
    }
}
