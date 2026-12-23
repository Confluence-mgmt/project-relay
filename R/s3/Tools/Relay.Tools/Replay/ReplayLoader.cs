using System;
using System.IO;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>Gets a replay from disk, for every command that needs one.</summary>
    public static class ReplayLoader
    {
        /// <summary>
        /// Like <see cref="MatchReplay.TryRead"/>, and a file that cannot be opened is unreadable too.
        /// It never reads more than a replay can have.
        /// </summary>
        public static ReplayReadStatus TryLoad(string path, out MatchReplay? replay, out string problem)
        {
            byte[] file;
            try
            {
                using var stream = File.OpenRead(path);
                using var bytes = new MemoryStream();
                var part = new byte[64 * 1024];
                int read;
                // One byte over the limit is enough for the reader to refuse it. The length of the stream is not asked,
                // because pipes and devices do not have one.
                while (bytes.Length <= MatchReplay.MaxFileBytes && (read = stream.Read(part, 0, part.Length)) > 0)
                    bytes.Write(part, 0, read);
                file = bytes.ToArray();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                replay = null;
                problem = e.Message;
                return ReplayReadStatus.Unreadable;
            }
            return MatchReplay.TryRead(file, out replay, out problem);
        }
    }
}
