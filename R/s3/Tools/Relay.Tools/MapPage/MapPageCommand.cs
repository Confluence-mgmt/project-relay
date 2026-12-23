using System;
using System.IO;

namespace Relay.Tools
{
    public sealed class MapPageCommand : ICliCommand
    {
        public string Name => "map-page";
        public string Help => "<out.html>  Draws the Crossroads map as one page.";

        public int Run(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("usage: relay-tools map-page <out.html>");
                return 2;
            }
            File.WriteAllText(args[0], MapPage.Render());
            Console.WriteLine($"Map drawn: {Path.GetFullPath(args[0])}");
            return 0;
        }
    }
}
