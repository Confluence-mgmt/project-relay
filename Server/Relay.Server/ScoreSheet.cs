using System;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>What each of the six did so far, counted from what the rules say happened. It decides nothing.</summary>
    internal sealed class ScoreSheet
    {
        private readonly int[] _takedowns = New(), _deaths = New(), _assists = New(), _lastHits = New(), _damage = New(), _gold = New();

        /// <summary>After every tick.</summary>
        public void Add(WorldState world, TickData tick)
        {
            foreach (var e in tick.Events)
            {
                bool isDamage = e.Kind == SimEventKind.Damage || e.Kind == SimEventKind.ShieldDamaged || e.Kind == SimEventKind.Executed;
                if (isDamage && world.FindHero(e.SourceId) is HeroState source && world.FindHero(e.TargetId) is HeroState target && source.Team != target.Team) _damage[source.Seat] += e.Amount;
            }
            foreach (var death in tick.Deaths)
            {
                if (death.Kind != UnitKind.Camp && !LaneNumbers.IsMinion(death.Kind)) continue;
                if (EntityIds.IsHero(death.KillerId)) _lastHits[SeatOf(death.KillerId)]++;
                // Both teams brought it down on the same tick. They share the pay, and it is a last hit of either.
                if (EntityIds.IsHero(death.RivalId)) _lastHits[SeatOf(death.RivalId)]++;
            }

            int paidFor = EntityIds.None;
            foreach (var said in tick.Announcements)
            {
                if (said.Kind == MatchEventKind.HeroFell) _deaths[SeatOf(said.UnitId)]++;
                if (said.Kind != MatchEventKind.GoldEarned) continue;
                _gold[SeatOf(said.UnitId)] += said.Amount;
                if (!EntityIds.IsHero(said.OtherId)) continue;
                // The rules pay whoever has the takedown first, and after him those who helped.
                (paidFor == said.OtherId ? _assists : _takedowns)[SeatOf(said.UnitId)]++;
                paidFor = said.OtherId;
            }
        }

        /// <summary>What a player of this team may know now (rulings R92 and R115).</summary>
        public ScoresMessage For(Team team) => new ScoresMessage(Enumerable.Range(0, WorldState.SeatCount)
            .Select(seat => new ScoreEntry(_takedowns[seat], _deaths[seat], _assists[seat], LineUp.TeamOf(seat) == team ? _lastHits[seat] : (int?)null)).ToArray(), false);

        /// <summary>All of it, for everyone. Only when the match is over.</summary>
        public ScoresMessage Final(WorldState world) => new ScoresMessage(Enumerable.Range(0, WorldState.SeatCount)
            .Select(seat => new ScoreEntry(_takedowns[seat], _deaths[seat], _assists[seat], _lastHits[seat], new FinalScore(world.Heroes[seat].Level, _damage[seat], _gold[seat]))).ToArray(), true);

        private static int[] New() => new int[WorldState.SeatCount];

        private static int SeatOf(int heroId) => heroId - EntityIds.FirstHero;
    }
}
