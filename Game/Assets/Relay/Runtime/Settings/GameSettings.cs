using System;
using System.Collections.Generic;

namespace Relay.Game
{
    /// <summary>Every setting but the keys. The order is that of the window.</summary>
    public enum SettingId
    {
        CastMode, AttackMoveMode, HitsBack,
        FollowAtStart, EdgeScroll, CameraSpeed, ViewWidth,
        Language, Colours, InterfaceSize, PointerSize, Shake, Flashes, Motion,
        Master, Music, Effects, Interface, Surroundings,
    }

    public enum SettingPage { Keys, Fight, Camera, Screen, Sound }

    public enum SettingKind { Switch, Choice, Slider }

    /// <summary>How an ability goes off. W is always immediate, whatever stands here.</summary>
    public enum CastMode { Quick, QuickWithSign, Normal }

    public enum AttackMoveMode { Click, Quick }

    /// <summary>Whom the colours of the two teams are made for.</summary>
    public enum ColourSight { Usual, Protan, Deutan, Tritan }

    /// <summary>One line of the one list of all settings: how it is called, what it can be, and what it is at the start.</summary>
    public sealed class SettingInfo
    {
        private SettingInfo(SettingId id, SettingPage page, SettingKind kind, string key, string name, string help, int start, int least, int most, int step,
            string unit, string[] options, string[] optionKeys)
        {
            Id = id;
            Page = page;
            Kind = kind;
            Key = key;
            Name = name;
            Help = help;
            Start = start;
            Least = least;
            Most = most;
            Step = step;
            Unit = unit;
            Options = options;
            OptionKeys = optionKeys;
        }

        public SettingId Id { get; }
        public SettingPage Page { get; }
        public SettingKind Kind { get; }

        /// <summary>In the file. Never change one.</summary>
        public string Key { get; }

        public string Name { get; }
        public string Help { get; }
        public int Start { get; }
        public int Least { get; }
        public int Most { get; }
        public int Step { get; }

        /// <summary>Behind the number of a slider.</summary>
        public string Unit { get; }

        /// <summary>What a choice or a switch can be, for the player.</summary>
        public IReadOnlyList<string> Options { get; }

        /// <summary>The same in the file. Never change one.</summary>
        public IReadOnlyList<string> OptionKeys { get; }

        public static readonly IReadOnlyList<SettingInfo> All = new[]
        {
            Choice(SettingId.CastMode, SettingPage.Fight, "cast", "Abilities", "Quick: on the press. With sign: on release. Normal: sign, then left click", ("quick", "Quick"), ("quick-sign", "Quick with sign"), ("normal", "Normal")),
            Choice(SettingId.AttackMoveMode, SettingPage.Fight, "attack-move", "Attack-move", "With a click as in League, or at once towards the mouse", ("click", "With a click"), ("quick", "Quick")),
            Switch(SettingId.HitsBack, SettingPage.Fight, "hits-back", "Hero hits back", "Without an order he attacks an enemy in reach. After Stop he does not", true),

            Switch(SettingId.FollowAtStart, SettingPage.Camera, "camera.follow", "Follow my hero", "How every match begins. A key changes it at any time", true),
            Switch(SettingId.EdgeScroll, SettingPage.Camera, "camera.edge", "Move at the edge", "While it does not follow: the mouse at the edge of the window moves it", true),
            Slider(SettingId.CameraSpeed, SettingPage.Camera, "camera.speed", "Speed", "Of the free picture, at the edge and with the keys", 18, 0, 30, 1, "m/s"),
            Slider(SettingId.ViewWidth, SettingPage.Camera, "camera.width", "How much you see", "From one side of the picture to the other. 34 is the most for everybody", 34, 26, 34, 1, "m"),

            Choice(SettingId.Language, SettingPage.Screen, "language", "Language", "More will come", ("en", "English")),
            Choice(SettingId.Colours, SettingPage.Screen, "colours", "Colours of the teams", "Made for eyes that see some colours alike", ("usual", "Blue and red"), ("protan", "Weak red"), ("deutan", "Weak green"), ("tritan", "Weak blue")),
            Slider(SettingId.InterfaceSize, SettingPage.Screen, "interface.size", "Size of the interface", "Bars, numbers and windows. Never larger than the window", 100, 80, 130, 5, "%"),
            Slider(SettingId.PointerSize, SettingPage.Screen, "pointer.size", "Size of the pointer", "Larger is easier to find in a crowd", 100, 100, 250, 25, "%"),
            Switch(SettingId.Shake, SettingPage.Screen, "shake", "Shaking picture", "Short, and only with the heaviest blows", false),
            Switch(SettingId.Flashes, SettingPage.Screen, "flashes", "Bright flashes", "Off: the same signs without sudden light", true),
            Switch(SettingId.Motion, SettingPage.Screen, "motion", "Trails and sparks", "Off: only what shows where something hits", true),

            Slider(SettingId.Master, SettingPage.Sound, "sound.all", "Everything", "All the others together", 80, 0, 100, 5, "%"),
            Slider(SettingId.Music, SettingPage.Sound, "sound.music", "Music", "", 60, 0, 100, 5, "%"),
            Slider(SettingId.Effects, SettingPage.Sound, "sound.effects", "Fights", "Blows, abilities and warnings", 100, 0, 100, 5, "%"),
            Slider(SettingId.Interface, SettingPage.Sound, "sound.interface", "Interface", "Clicks, the shop, pings", 80, 0, 100, 5, "%"),
            Slider(SettingId.Surroundings, SettingPage.Sound, "sound.surroundings", "Surroundings", "Wind, water, the forest", 60, 0, 100, 5, "%"),
        };

        public static SettingInfo Of(SettingId id) => All[(int)id];

        /// <summary>The nearest value it can have.</summary>
        public int Allowed(int value)
        {
            if (value <= Least) return Least;
            return value >= Most ? Most : Math.Min(Most, Least + (int)Math.Round((value - Least) / (double)Step, MidpointRounding.AwayFromZero) * Step);
        }

        /// <summary>For the file.</summary>
        public string Write(int value) => Kind == SettingKind.Slider ? value.ToString(System.Globalization.CultureInfo.InvariantCulture) : OptionKeys[value];

        /// <summary>From the file. A number outside of what is allowed counts as the nearest one, everything else that makes no sense is refused.</summary>
        public bool TryRead(string text, out int value)
        {
            value = Start;
            if (Kind == SettingKind.Slider)
            {
                if (!int.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out int number)) return false;
                value = Allowed(number);
                return true;
            }
            for (int i = 0; i < OptionKeys.Count; i++)
                if (string.Equals(OptionKeys[i], text, StringComparison.OrdinalIgnoreCase))
                {
                    value = i;
                    return true;
                }
            return false;
        }

        private static SettingInfo Switch(SettingId id, SettingPage page, string key, string name, string help, bool isOn) =>
            new SettingInfo(id, page, SettingKind.Switch, key, name, help, isOn ? 1 : 0, 0, 1, 1, "", new[] { "Off", "On" }, new[] { "off", "on" });

        /// <summary>The first option is the one at the start.</summary>
        private static SettingInfo Choice(SettingId id, SettingPage page, string key, string name, string help, params (string Key, string Name)[] options) =>
            new SettingInfo(id, page, SettingKind.Choice, key, name, help, 0, 0, options.Length - 1, 1, "", Array.ConvertAll(options, o => o.Name), Array.ConvertAll(options, o => o.Key));

        private static SettingInfo Slider(SettingId id, SettingPage page, string key, string name, string help, int start, int least, int most, int step, string unit) =>
            new SettingInfo(id, page, SettingKind.Slider, key, name, help, start, least, most, step, unit, Array.Empty<string>(), Array.Empty<string>());
    }

    /// <summary>All that a player has set. It is always complete and always makes sense, whatever file it came from.</summary>
    public sealed class GameSettings
    {
        private readonly int[] values = new int[SettingInfo.All.Count];

        public GameSettings()
        {
            for (int i = 0; i < values.Length; i++) values[i] = SettingInfo.All[i].Start;
        }

        public KeySet Keys { get; } = new KeySet();

        private int changes;

        /// <summary>Goes up with every change, that of a key included. Whoever uses a setting looks again when it has moved.</summary>
        public int Version => changes + Keys.Version;

        public int this[SettingId id] => values[(int)id];

        public bool IsOn(SettingId id) => values[(int)id] != 0;

        public CastMode CastMode => (CastMode)this[SettingId.CastMode];
        public AttackMoveMode AttackMoveMode => (AttackMoveMode)this[SettingId.AttackMoveMode];
        public ColourSight Colours => (ColourSight)this[SettingId.Colours];

        /// <summary>How loud something is, from 0 to 1, with <see cref="SettingId.Master"/> in it.</summary>
        public float LoudnessOf(SettingId sound) => (sound == SettingId.Master ? 1f : this[SettingId.Master] / 100f) * this[sound] / 100f;

        /// <summary>The nearest value that is allowed. What the file had and we could not read is gone now: he has decided.</summary>
        /// <returns>Whether it is another one than before.</returns>
        public bool Set(SettingId id, int value)
        {
            Unread.Remove(SettingInfo.Of(id).Key);
            value = SettingInfo.Of(id).Allowed(value);
            if (values[(int)id] == value) return false;
            values[(int)id] = value;
            changes++;
            return true;
        }

        /// <summary>Everything on a page as at the start.</summary>
        public void Reset(SettingPage page)
        {
            if (page == SettingPage.Keys)
            {
                Keys.Reset(KeyPreset.League);
                UnreadKeys.Clear();
            }
            foreach (SettingInfo info in SettingInfo.All) if (info.Page == page) Set(info.Id, info.Start);
        }

        // ---- for the file ----------------------------------------------------------------------------------------------------------------

        /// <summary>The version of the program that wrote the file last, if it is a newer one than this.</summary>
        internal int FileVersion { get; set; } = SettingsText.Version;

        /// <summary>Entries that this version does not know, as they stood there. A newer one may have written them, and wants them back.</summary>
        public List<string> Unknown { get; } = new List<string>();

        /// <summary>Entries that it knows, with a value that it does not. They go back into the file until he changes them.</summary>
        internal Dictionary<string, string> Unread { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The same for keys, with those keys of the line that we did know. The line goes back as long as he has not changed them.</summary>
        internal Dictionary<GameAction, (string Line, GameKey First, GameKey Second)> UnreadKeys { get; } = new Dictionary<GameAction, (string, GameKey, GameKey)>();

        /// <summary>What went wrong while reading, in words for the player. Usually nothing.</summary>
        public List<string> Notes { get; } = new List<string>();
    }
}
