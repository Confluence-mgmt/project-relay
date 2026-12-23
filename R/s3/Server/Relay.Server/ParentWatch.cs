using System;
using System.IO;
using System.Threading;

namespace Relay.Server
{
    /// <summary>
    /// For a process that another one started with a pipe as its input: ends this process when that pipe closes.
    /// The system closes it however the parent ends, so nothing stays behind even when the parent is killed.
    /// </summary>
    public static class ParentWatch
    {
        public const string Option = "--child";
        public const int ExitCode = 3;

        public static void Start()
        {
            var input = Console.OpenStandardInput();
            new Thread(() =>
            {
                try
                {
                    var nothing = new byte[16];
                    while (input.Read(nothing, 0, nothing.Length) > 0) { }
                }
                catch (IOException) { }
                Environment.Exit(ExitCode);
            }) { IsBackground = true, Name = "parent watch" }.Start();
        }
    }
}
