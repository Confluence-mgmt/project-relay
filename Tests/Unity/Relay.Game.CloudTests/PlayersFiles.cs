using System.IO;
using UnityEngine;

namespace Relay.Game.Tests
{
    /// <summary>What a game keeps on the disk when it closes. A test that sets something throws it away, or the next one would begin with it.</summary>
    internal static class PlayersFiles
    {
        public static void Forget()
        {
            if (Directory.Exists(Application.persistentDataPath)) Directory.Delete(Application.persistentDataPath, recursive: true);
        }
    }
}
