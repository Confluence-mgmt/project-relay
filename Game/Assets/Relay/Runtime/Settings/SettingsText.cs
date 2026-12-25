using System;
using System.Collections.Generic;
using System.Text;

namespace Relay.Game
{
    /// <summary>
    /// The settings as text: one line for each, "name = value", between a version at the top and the word "end" at the bottom. Without that word the
    /// file is not whole. Reading never fails: what cannot be read is as at the start.
    /// </summary>
    public static class SettingsText
    {
        public const int Version = 1;
        public const string KeyPrefix = "key.";

        private const string Head = "version", Last = "end", NoKey = "none";
        private const int LongestLine = 400, MostUnknown = 500;

        public static string Write(GameSettings settings)
        {
            var text = new StringBuilder("# Relay. Take out a line, and that setting is as at the start.\n");
            text.Append(Head).Append(' ').Append(Math.Max(Version, settings.FileVersion)).Append('\n');
            foreach (SettingInfo info in SettingInfo.All) Add(info.Key, info.Write(settings[info.Id]));
            foreach (ActionInfo action in ActionInfo.All)
            {
                GameKey first = settings.Keys.Of(action.Action, 0), second = settings.Keys.Of(action.Action, 1);
                bool isAsRead = settings.UnreadKeys.TryGetValue(action.Action, out var read) && read.First == first && read.Second == second;
                // "none, B" keeps the second one second.
                Add(KeyPrefix + action.Id, isAsRead ? read.Line : second == GameKey.None ? NameOf(first) : $"{NameOf(first)}, {second}");
            }
            foreach (string line in settings.Unknown) text.Append(line).Append('\n');
            return text.Append(Last).Append('\n').ToString();

            void Add(string name, string value) => text.Append(name).Append(" = ").Append(settings.Unread.TryGetValue(name, out string unread) ? unread : value).Append('\n');
        }

        private static string NameOf(GameKey key) => key == GameKey.None ? NoKey : key.ToString();

        /// <summary>Whether it was written to its end. A computer that stops in the middle leaves the beginning, or nothing but zeros.</summary>
        public static bool IsWhole(string text)
        {
            if (text == null) return false;
            string[] lines = text.TrimEnd().Split('\n');
            return lines[lines.Length - 1].Trim() == Last && text.IndexOf('\0') < 0;
        }

        /// <summary>Whatever makes sense in it. For the rest there are notes.</summary>
        public static GameSettings Read(string text)
        {
            var settings = new GameSettings();
            var entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > LongestLine || line.StartsWith("#")) continue;
                if (line.StartsWith(Head + " ") && int.TryParse(line.Substring(Head.Length + 1), out int version))
                {
                    settings.FileVersion = Math.Max(Version, version);
                    continue;
                }
                int sign = line.IndexOf('=');
                if (sign <= 0) continue;
                string name = line.Substring(0, sign).Trim();
                if (!IsName(name) || HasControl(line)) continue;
                if (!entries.ContainsKey(name)) order.Add(name);
                entries[name] = line.Substring(sign + 1).Trim(); // the last one counts
            }

            foreach (SettingInfo info in SettingInfo.All)
            {
                if (!Take(info.Key, out string value)) continue;
                if (info.TryRead(value, out int number)) settings.Set(info.Id, number);
                else settings.Unread[info.Key] = value;
            }
            ReadKeys(settings, Take);
            foreach (string name in order)
                if (entries.TryGetValue(name, out string value) && settings.Unknown.Count < MostUnknown) settings.Unknown.Add($"{name} = {value}");
            return settings;

            // What is left in the end is what nobody knew.
            bool Take(string name, out string value)
            {
                bool isThere = entries.TryGetValue(name, out value);
                entries.Remove(name);
                return isThere;
            }
        }

        private delegate bool Taker(string name, out string value);

        /// <summary>First what stands in the file, in the order of the list. Then the actions that are not in it get their usual keys, if nobody has them.</summary>
        private static void ReadKeys(GameSettings settings, Taker take)
        {
            KeySet keys = settings.Keys;
            keys.ClearAll();
            var missing = new List<ActionInfo>();
            var unread = new List<(GameAction Action, string Line)>();
            foreach (ActionInfo action in ActionInfo.All)
            {
                if (!take(KeyPrefix + action.Id, out string value))
                {
                    missing.Add(action);
                    continue;
                }
                string[] names = value.Split(',');
                bool isKnown = names.Length <= KeySet.Places, hasLost = false;
                for (int place = 0; place < names.Length && place < KeySet.Places; place++)
                {
                    string name = names[place].Trim();
                    if (string.Equals(name, NoKey, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!KeyNames.TryRead(name, out GameKey key)) isKnown = false;
                    else if (keys.Set(action.Action, place, key, out GameAction other) == KeyResult.Clash)
                    {
                        hasLost = true;
                        settings.Notes.Add($"{KeyNames.Of(key)} was on two actions. It is on {ActionInfo.Of(other).Name} now, not on {action.Name}");
                    }
                }
                // A line that lost a key does not go back, or it would claim that key again tomorrow.
                if (!isKnown && !hasLost) unread.Add((action.Action, value));
            }
            foreach (ActionInfo action in missing)
            {
                for (int place = 0; place < KeySet.Places; place++)
                    keys.Set(action.Action, place, KeySet.PresetKey(KeyPreset.League, action.Action, place), out _);
                GameKey usual = KeySet.PresetKey(KeyPreset.League, action.Action, 0);
                if (!keys.HasKey(action.Action) && keys.ActionOf(usual) is GameAction owner)
                    settings.Notes.Add($"{action.Name} is new and has no key: {KeyNames.Of(usual)} is on {ActionInfo.Of(owner).Name}");
            }
            foreach (var (action, line) in unread) settings.UnreadKeys[action] = (line, keys.Of(action, 0), keys.Of(action, 1));
        }

        private static bool IsName(string name)
        {
            foreach (char c in name)
                if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '.' || c == '-' || c == '_')) return false;
            return name.Length > 0;
        }

        private static bool HasControl(string line)
        {
            foreach (char c in line) if (char.IsControl(c)) return true;
            return false;
        }
    }
}
