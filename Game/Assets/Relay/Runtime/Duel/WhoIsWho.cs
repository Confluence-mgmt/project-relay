using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>Who plays whom, as the server said it last, ready to be written. The names are only made again when something has changed.</summary>
    public sealed class WhoIsWho
    {
        private readonly string[] names = new string[WorldState.SeatCount], heroes = new string[WorldState.SeatCount], players = new string[WorldState.SeatCount];
        private readonly string[] left = new string[WorldState.SeatCount]; // the player who was here before
        private readonly Queue<string> news = new Queue<string>();
        private LineUp read;
        private int readFor;

        /// <summary>False before the server has answered. Then nobody has a hero or a player.</summary>
        public bool IsKnown => read != null;

        /// <summary>The hero on this seat.</summary>
        public string HeroOf(int seat) => heroes[seat];

        /// <summary>Whoever plays there. A bot is called one.</summary>
        public string PlayerOf(int seat) => players[seat];

        /// <summary>Call it every frame.</summary>
        /// <param name="lineUp">Null before the server has answered.</param>
        /// <param name="ownHeroId">The own one is YOU.</param>
        public void Read(LineUp lineUp, int ownHeroId)
        {
            if (lineUp == null || lineUp == read && ownHeroId == readFor) return;
            LineUp before = read;
            read = lineUp;
            readFor = ownHeroId;
            for (int seat = 0; seat < names.Length; seat++)
            {
                SeatEntry entry = lineUp.Seats[seat];
                int id = seat + EntityIds.FirstHero;
                Team team = LineUp.TeamOf(seat);
                string plain = DuelText.NameOf(id, team, false);
                names[seat] = id == ownHeroId ? "YOU" : entry.Holder == SeatHolder.Player ? $"{entry.Name} ({entry.Hero})"
                    : entry.Holder == SeatHolder.Bot ? $"{DuelText.NameOf(team)} {entry.Hero} Bot" : plain;
                heroes[seat] = $"{entry.Hero}";
                players[seat] = entry.Holder == SeatHolder.Player ? entry.Name : entry.Holder == SeatHolder.Bot ? "Bot" : "nobody";
                if (before == null) continue;

                // The seats that bots fill at the start are no news. One who stands in for a player is.
                SeatEntry was = before.Seats[seat];
                if (was.Holder == entry.Holder && was.Name == entry.Name) continue;
                string hero = $"{DuelText.NameOf(team)} {entry.Hero}";
                if (was.Holder == SeatHolder.Player && entry.Holder != SeatHolder.Player) news.Enqueue($"{left[seat] = was.Name} has left ({hero})");
                if (entry.Holder == SeatHolder.Bot && left[seat] != null) news.Enqueue($"A bot plays {hero} for {left[seat]}");
                if (entry.Holder == SeatHolder.Player)
                {
                    news.Enqueue($"{entry.Name} {(left[seat] == entry.Name ? "is back as" : "plays")} {hero}");
                    left[seat] = null;
                }
            }
        }

        /// <summary>What everybody calls this hero.</summary>
        public string NameOf(int heroId) => names[heroId - EntityIds.FirstHero]
            ?? DuelText.NameOf(heroId, LineUp.TeamOf(heroId - EntityIds.FirstHero), false);

        /// <summary>Each line comes out once.</summary>
        public bool TryTakeNews(out string line) => news.TryDequeue(out line);
    }
}
