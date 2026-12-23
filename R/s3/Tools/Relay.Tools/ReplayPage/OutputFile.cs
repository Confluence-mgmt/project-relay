using System;
using System.IO;

namespace Relay.Tools
{
    internal static class OutputFile
    {
        /// <summary>False when the file cannot be written, for example because its folder does not exist. The reason is then in errors.</summary>
        public static bool TryWrite(string path, byte[] content, TextWriter errors)
        {
            try
            {
                File.WriteAllBytes(path, content);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                errors.WriteLine($"{path}: cannot be written. {e.Message}");
                return false;
            }
        }
    }
}
