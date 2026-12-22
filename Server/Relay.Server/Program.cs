using System;

namespace Relay.Server
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
#if RELAY_DEV
            return DevServer.Run(args);
#else
            Console.Error.WriteLine("relay-server: this release build has no network yet, so nobody can join. Steam comes later. For a local test use scripts/server.sh.");
            return 1;
#endif
        }
    }
}
