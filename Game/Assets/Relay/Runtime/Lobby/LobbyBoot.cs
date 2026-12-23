using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Puts the screens around the match on the window.</summary>
    public static class LobbyBoot
    {
        /// <summary>Until Steam says who somebody is, he is whoever he says. Only a service on this machine believes that.</summary>
        private const string Nobody = "Player";

        public static LobbyWindow Open(DuelScreen duel, LaunchOptions options)
        {
            var file = new SettingsFile(new SettingsDisk(Path.Combine(Application.persistentDataPath, "Settings")));
            string name = string.IsNullOrWhiteSpace(options.Name) ? Nobody : options.Name;
            var lobby = new LobbyWindow(() => new RoomsOnline(options.Service, () => Task.FromResult(name)), new DuelScreenDoor(duel), new SettingsWindow(file.Load(), file), () => Application.Quit(0));
            // Whatever the match gets later, such as the shop, goes in between.
            duel.Windows.Add(lobby.Below);
            duel.Windows.Add(lobby);
            return lobby;
        }
    }
}
