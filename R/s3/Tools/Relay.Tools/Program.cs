using System;
using System.Collections.Generic;
using System.Linq;

namespace Relay.Tools
{
    public static class Program
    {
        public static IReadOnlyList<ICliCommand> Commands() =>
            typeof(Program).Assembly.GetTypes()
                .Where(t => typeof(ICliCommand).IsAssignableFrom(t) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null)
                .Select(t => (ICliCommand)Activator.CreateInstance(t)!)
                .OrderBy(c => c.Name, StringComparer.Ordinal)
                .ToList();

        public static int Main(string[] args)
        {
            var commands = Commands();
            var match = args.Length == 0 ? null : commands.FirstOrDefault(c => c.Name == args[0]);
            if (match != null) return match.Run(args.Skip(1).ToArray());

            Console.Error.WriteLine("usage: relay-tools <command> [args]");
            foreach (var c in commands) Console.Error.WriteLine($"  {c.Name}  {c.Help}");
            return 2;
        }
    }
}
