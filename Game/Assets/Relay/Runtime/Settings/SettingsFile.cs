using System;
using System.IO;
using System.Text;
using System.Threading;

namespace Relay.Game
{
    /// <summary>The few things that the settings want from a disk. In a test it can stop in the middle of any of them.</summary>
    public interface ISettingsDisk
    {
        /// <summary>Null if there is no such file. If there is one and it cannot be read now, that is an exception.</summary>
        string Read(string name);

        /// <summary>Returns when it is really on the disk.</summary>
        void Write(string name, string text);

        void Delete(string name);

        /// <summary>Nothing may be there yet.</summary>
        void Move(string from, string to);
    }

    /// <summary>A folder of this PC.</summary>
    public sealed class SettingsDisk : ISettingsDisk
    {
        private const long Longest = 1 << 20; // nobody has a megabyte of settings

        private readonly string folder;

        public SettingsDisk(string folder) => this.folder = folder;

        public string Read(string name)
        {
            // Not File.Exists: that says "no" as well when it could not look.
            try
            {
                using (var stream = new FileStream(Path.Combine(folder, name), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    return stream.Length > Longest ? "" : reader.ReadToEnd();
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }

        public void Write(string name, string text)
        {
            Directory.CreateDirectory(folder);
            byte[] bytes = new UTF8Encoding(false).GetBytes(text);
            using (var stream = new FileStream(Path.Combine(folder, name), FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        public void Delete(string name) => File.Delete(Path.Combine(folder, name));
        public void Move(string from, string to) => File.Move(Path.Combine(folder, from), Path.Combine(folder, to));
    }

    /// <summary>
    /// Keeps the settings on the disk. A new file is first written whole beside the old one, and then takes its place. So at every moment there is a whole
    /// one, the new or the old, wherever the PC stops. Nothing in here ever stops the game: without a disk the settings last until it is closed.
    /// <para>A file that is there but cannot be read, because a virus scanner has it for example, is never written over.</para>
    /// </summary>
    public sealed class SettingsFile
    {
        public const string Name = "settings.txt", New = "settings.new.txt", Old = "settings.old.txt", Broken = "settings.broken.txt";

        public const string NotRead = "Your settings could not be read. Restart the game. No change is kept until then";

        private const int Tries = 5, WaitMilliseconds = 40;

        private readonly ISettingsDisk disk;
        private string unread; // why Load could not read a file that is there

        public SettingsFile(ISettingsDisk disk) => this.disk = disk;

        /// <summary>Why the last <see cref="Save"/> did not work. Null if it did.</summary>
        public string Problem { get; private set; }

        /// <summary>The newest whole file there is. If none is whole, whatever can be read, and if there is nothing, the settings of the start.</summary>
        /// <remarks>If a file could not be read, also not a moment later, a note says so, and <see cref="Save"/> does nothing until a later Load has read it.</remarks>
        public GameSettings Load()
        {
            unread = null;
            int tries = Tries; // for all files together, or a broken disk would hold up the game
            GameSettings settings = Newest(ref tries);
            if (unread == null) return settings;
            settings.Notes.Clear();
            settings.Notes.Add(NotRead);
            return settings;
        }

        private GameSettings Newest(ref int tries)
        {
            // The new one is only there when somebody stopped before it took its place, and then it is the last word.
            foreach (string name in new[] { New, Name, Old })
            {
                string text = Read(name, ref tries);
                if (!SettingsText.IsWhole(text)) continue;
                GameSettings whole = SettingsText.Read(text);
                if (name == Old) whole.Notes.Insert(0, "Your settings were damaged. These are the ones from before");
                return whole;
            }
            string rest = Read(Name, ref tries);
            GameSettings settings = SettingsText.Read(rest);
            if (rest != null) settings.Notes.Insert(0, "Your settings were damaged. What could not be read is as at the start");
            return settings;
        }

        /// <returns>False if it did not work: see <see cref="Problem"/>.</returns>
        public bool Save(GameSettings settings)
        {
            if (unread != null)
            {
                Problem = unread;
                return false;
            }
            try
            {
                // Left over from a save that did not come to its end, and perhaps the only one with the newest settings. So it is not written over.
                if (SettingsText.IsWhole(disk.Read(New))) PutInPlace();
                disk.Write(New, SettingsText.Write(settings));
                PutInPlace();
                Problem = null;
                return true;
            }
            catch (Exception problem) when (IsOfTheDisk(problem))
            {
                Problem = problem.Message;
                return false;
            }
        }

        /// <summary>The new file takes the place of the one before.</summary>
        private void PutInPlace()
        {
            string before = disk.Read(Name);
            if (before != null)
            {
                // A damaged one never takes the place of the last good one. It is put aside, so that somebody can look at it.
                string aside = SettingsText.IsWhole(before) ? Old : Broken;
                disk.Delete(aside);
                disk.Move(Name, aside);
            }
            disk.Move(New, Name);
        }

        /// <summary>Null if it is not there, or if it cannot be read: then <see cref="unread"/> says why.</summary>
        private string Read(string name, ref int tries)
        {
            while (true)
            {
                try
                {
                    return disk.Read(name);
                }
                catch (Exception problem) when (IsOfTheDisk(problem))
                {
                    if (--tries <= 0)
                    {
                        unread = problem.Message;
                        return null;
                    }
                }
                Thread.Sleep(WaitMilliseconds);
            }
        }

        private static bool IsOfTheDisk(Exception problem) => problem is IOException || problem is UnauthorizedAccessException || problem is NotSupportedException || problem is System.Security.SecurityException;
    }
}
