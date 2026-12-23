using System;
using System.IO;
using System.Text;

namespace Relay.Game
{
    /// <summary>The few things that the settings want from a disk. In a test it can stop in the middle of any of them.</summary>
    public interface ISettingsDisk
    {
        /// <summary>Null if there is no such file.</summary>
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
            var file = new FileInfo(Path.Combine(folder, name));
            return !file.Exists ? null : file.Length > Longest ? "" : File.ReadAllText(file.FullName, Encoding.UTF8);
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
    /// </summary>
    public sealed class SettingsFile
    {
        public const string Name = "settings.txt", New = "settings.new.txt", Old = "settings.old.txt", Broken = "settings.broken.txt";

        private readonly ISettingsDisk disk;

        public SettingsFile(ISettingsDisk disk) => this.disk = disk;

        /// <summary>Why the last <see cref="Save"/> did not work. Null if it did.</summary>
        public string Problem { get; private set; }

        /// <summary>The newest whole file there is. If none is whole, whatever can be read, and if there is nothing, the settings of the start.</summary>
        public GameSettings Load()
        {
            // The new one is only there when somebody stopped before it took its place, and then it is the last word.
            foreach (string name in new[] { New, Name, Old })
            {
                string text = Read(name);
                if (!SettingsText.IsWhole(text)) continue;
                GameSettings whole = SettingsText.Read(text);
                if (name == Old) whole.Notes.Add("Your settings were damaged. These are the ones from before");
                return whole;
            }
            string rest = Read(Name);
            GameSettings settings = SettingsText.Read(rest);
            if (rest != null) settings.Notes.Add("Your settings were damaged. What could not be read is as at the start");
            return settings;
        }

        /// <returns>False if it did not work: see <see cref="Problem"/>.</returns>
        public bool Save(GameSettings settings)
        {
            try
            {
                string before = Read(Name);
                disk.Write(New, SettingsText.Write(settings));
                if (before != null)
                {
                    // A damaged one never takes the place of the last good one. It is put aside, so that somebody can look at it.
                    string aside = SettingsText.IsWhole(before) ? Old : Broken;
                    disk.Delete(aside);
                    disk.Move(Name, aside);
                }
                disk.Move(New, Name);
                Problem = null;
                return true;
            }
            catch (Exception problem) when (IsOfTheDisk(problem))
            {
                Problem = problem.Message;
                return false;
            }
        }

        private string Read(string name)
        {
            try
            {
                return disk.Read(name);
            }
            catch (Exception problem) when (IsOfTheDisk(problem))
            {
                return null;
            }
        }

        private static bool IsOfTheDisk(Exception problem) => problem is IOException || problem is UnauthorizedAccessException || problem is NotSupportedException || problem is System.Security.SecurityException;
    }
}
