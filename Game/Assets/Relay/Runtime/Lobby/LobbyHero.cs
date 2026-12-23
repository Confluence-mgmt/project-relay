using System;
using System.Collections.Generic;
using Relay.Client.Rooms;

namespace Relay.Game
{
    /// <summary>What somebody has to know of a hero to pick him.</summary>
    public sealed class LobbyHero
    {
        private LobbyHero(string id, string name, RoomRole role, string line, string more) => (Id, Name, Role, Line, More) = (id, name, role, line, more);

        /// <summary>The ones that can be played. The service knows them by the same names.</summary>
        public static IReadOnlyList<LobbyHero> All { get; } = new[]
        {
            new LobbyHero("jinwoo", "Jinwoo", RoomRole.Jungle, "Fights up close", "Blocks your hit and answers it"),
            new LobbyHero("braum", "Braum", RoomRole.Solo, "Protects his team", "Stands in front and takes the hits"),
            new LobbyHero("kite", "Kite", RoomRole.Carry, "Shoots from far away", "Strong at a distance, weak up close"),
        };

        public string Id { get; }
        public string Name { get; }

        /// <summary>The place he is made for. Everybody may play him anywhere.</summary>
        public RoomRole Role { get; }

        public string Line { get; }
        public string More { get; }

        /// <summary>Null for one that this game does not know.</summary>
        public static LobbyHero Of(string id)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
