using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>A hero as far as experience cares, at the moment something died.</summary>
    public readonly struct ExperienceTaker
    {
        /// <param name="hasPart">He gets his share from anywhere, dead or alive: when a hero died, whoever killed or helped (<see cref="TakedownRules"/>),
        /// and when a minion died, whoever had the last hit (ruling R119).</param>
        public ExperienceTaker(int heroId, Team team, Vec2 place, bool isAlive, int level, bool hasPart = false)
        {
            if (heroId <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(heroId));
            HeroId = heroId;
            Team = team;
            Place = place;
            IsAlive = isAlive;
            Level = LevelRules.Checked(level);
            HasPart = hasPart;
        }

        public int HeroId { get; }
        public Team Team { get; }
        public Vec2 Place { get; }
        public bool IsAlive { get; }
        public int Level { get; }
        public bool HasPart { get; }
    }

    /// <summary>Experience for one hero, in hundredths.</summary>
    public readonly struct ExperienceShare
    {
        public ExperienceShare(int heroId, int hundredths) => (HeroId, Hundredths) = (heroId, hundredths);

        public int HeroId { get; }
        public int Hundredths { get; }
    }

    /// <summary>
    /// Who gets experience for what (docs/design/STATS.md, "Levels"). Every share is a whole number of hundredths, so nothing is rounded. The
    /// answer is sorted by hero, whatever the order of the question. Gates, cores and the Smith give none.
    /// </summary>
    public static class ExperienceRules
    {
        /// <summary>
        /// A minion or ram: every living enemy hero within 12 m, the edge included, and whoever had the last hit from wherever (ruling R119). Seen
        /// or not (ruling R118). Gates, cores and the Smith give nobody anything. Heroes and camps have their own calls.
        /// </summary>
        /// <param name="team">Whose minion it was.</param>
        public static ExperienceShare[] ForMinion(UnitKind kind, Team team, Vec2 place, IReadOnlyList<ExperienceTaker> heroes)
        {
            int worth = kind switch
            {
                UnitKind.MeleeMinion => StatTable.MeleeExperience,
                UnitKind.RangedMinion => StatTable.RangedExperience,
                UnitKind.SiegeRam => StatTable.RamExperience,
                UnitKind.Gate => 0,
                UnitKind.Core => 0,
                UnitKind.Boss => 0,
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
            if (worth == 0) return Array.Empty<ExperienceShare>();
            var takers = Takers(heroes, h => h.Team != team && (h.HasPart || IsNear(h, place)));
            return Shares(takers, _ => worth * SharePercent(takers.Count));
        }

        /// <summary>
        /// A hero: everyone who had a part in it, dead or alive, and every living enemy within 12 m. Who is behind in levels gets more.
        /// </summary>
        /// <param name="level">Of the dead hero.</param>
        public static ExperienceShare[] ForHero(int level, Team team, Vec2 place, IReadOnlyList<ExperienceTaker> heroes)
        {
            int worth = StatTable.HeroExperience + StatTable.HeroExperiencePerLevel * LevelRules.Checked(level);
            var takers = Takers(heroes, h => h.Team != team && (h.HasPart || IsNear(h, place)));
            // A multiple of 10 times a multiple of 20, so the 100 always divides it.
            return Shares(takers, h => worth * SharePercent(takers.Count) * PercentApart(level, h.Level) / 100);
        }

        /// <summary>A camp: whoever killed it. When both teams did on one tick, each gets half, as with its gold (ruling R41).</summary>
        public static int ForCamp(bool isShared = false) => 100 * StatTable.CampExperience / (isShared ? 2 : 1);

        /// <summary>
        /// How much more or less a dead hero is worth, in percent. One level up or down makes no difference. Each further one is 20 points,
        /// between 40 and 200.
        /// </summary>
        public static int PercentApart(int deadLevel, int takerLevel)
        {
            int apart = LevelRules.Checked(deadLevel) - LevelRules.Checked(takerLevel);
            int counted = apart > 1 ? apart - 1 : apart < -1 ? apart + 1 : 0;
            return Math.Max(StatTable.LeastPercentApart, Math.Min(StatTable.MostPercentApart, 100 + StatTable.PercentPerLevelApart * counted));
        }

        private static bool IsNear(ExperienceTaker hero, Vec2 place) => hero.IsAlive && Ranges.InRange(hero.Place, place, StatTable.ExperienceRangeMm);

        private static int SharePercent(int takers) => StatTable.SharePercent[Math.Min(takers, StatTable.SharePercent.Count) - 1];

        private static List<ExperienceTaker> Takers(IReadOnlyList<ExperienceTaker> heroes, Func<ExperienceTaker, bool> gets)
        {
            if (heroes == null) throw new ArgumentNullException(nameof(heroes));
            var takers = new List<ExperienceTaker>();
            for (int i = 0; i < heroes.Count; i++) if (gets(heroes[i])) takers.Add(heroes[i]);
            takers.Sort((a, b) => a.HeroId.CompareTo(b.HeroId));
            return takers;
        }

        private static ExperienceShare[] Shares(List<ExperienceTaker> takers, Func<ExperienceTaker, int> hundredths)
        {
            var shares = new ExperienceShare[takers.Count];
            for (int i = 0; i < shares.Length; i++) shares[i] = new ExperienceShare(takers[i].HeroId, hundredths(takers[i]));
            return shares;
        }
    }
}
