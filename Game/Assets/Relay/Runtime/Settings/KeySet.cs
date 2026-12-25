using System;
using System.Collections.Generic;

namespace Relay.Game
{
    /// <summary>Everything that has a key in a match. The numbers stay in the program, in the file stands <see cref="ActionInfo.Id"/>.</summary>
    public enum GameAction
    {
        Move, AttackMove, Stop, Hold, Q, W, E, R,
        Shop, BuyNext, TakeBack, Sell,
        Centre, Follow, LookUp, LookDown, LookLeft, LookRight,
        Recall, Interact, Ping, Table, ChooseLeft, ChooseRight,
    }

    public enum ActionGroup { Fight, Shop, Camera, Match }

    /// <summary>One line of the one list of all actions.</summary>
    public sealed class ActionInfo
    {
        private ActionInfo(GameAction action, ActionGroup group, string id, string name, string help) => (Action, Group, Id, Name, Help) = (action, group, id, name, help);

        public GameAction Action { get; }
        public ActionGroup Group { get; }

        /// <summary>In the file. Never change one.</summary>
        public string Id { get; }

        public string Name { get; }
        public string Help { get; }

        /// <summary>In the order of <see cref="GameAction"/>. A new action needs its line here, its keys in <see cref="KeySet"/>, and nothing else.</summary>
        public static readonly IReadOnlyList<ActionInfo> All = new[]
        {
            new ActionInfo(GameAction.Move, ActionGroup.Fight, "move", "Move and attack", "Click the ground to walk, an enemy to attack him"),
            new ActionInfo(GameAction.AttackMove, ActionGroup.Fight, "attack-move", "Attack-move", "Walk there and attack whoever comes into reach"),
            new ActionInfo(GameAction.Stop, ActionGroup.Fight, "stop", "Stop", "Forget every order"),
            new ActionInfo(GameAction.Hold, ActionGroup.Fight, "hold", "Hold", "Stand still and attack only what is in reach"),
            new ActionInfo(GameAction.Q, ActionGroup.Fight, "q", "First ability", "The Q of your hero"),
            new ActionInfo(GameAction.W, ActionGroup.Fight, "w", "Second ability", "The W of your hero, his defence"),
            new ActionInfo(GameAction.E, ActionGroup.Fight, "e", "Third ability", "The E of your hero"),
            new ActionInfo(GameAction.R, ActionGroup.Fight, "r", "Ultimate", "The R of your hero"),
            new ActionInfo(GameAction.Shop, ActionGroup.Shop, "shop", "Shop", "Open and close it"),
            new ActionInfo(GameAction.BuyNext, ActionGroup.Shop, "buy-next", "Buy next item", "What the shop recommends for your hero"),
            new ActionInfo(GameAction.TakeBack, ActionGroup.Shop, "shop-undo", "Take back", "The last thing you bought or sold, while you are at home"),
            new ActionInfo(GameAction.Sell, ActionGroup.Shop, "shop-sell", "Sell", "The item you point at in the open shop"),
            new ActionInfo(GameAction.Centre, ActionGroup.Camera, "camera-centre", "Look at my hero", "As long as you hold it"),
            new ActionInfo(GameAction.Follow, ActionGroup.Camera, "camera-follow", "Follow on / off", "The picture goes along with your hero, or stays"),
            new ActionInfo(GameAction.LookUp, ActionGroup.Camera, "camera-up", "Look up", "Moves the picture while it does not follow"),
            new ActionInfo(GameAction.LookDown, ActionGroup.Camera, "camera-down", "Look down", "Moves the picture while it does not follow"),
            new ActionInfo(GameAction.LookLeft, ActionGroup.Camera, "camera-left", "Look left", "Moves the picture while it does not follow"),
            new ActionInfo(GameAction.LookRight, ActionGroup.Camera, "camera-right", "Look right", "Moves the picture while it does not follow"),
            new ActionInfo(GameAction.Recall, ActionGroup.Match, "recall", "Go home", "Five seconds without moving, then you are at the fountain"),
            new ActionInfo(GameAction.Interact, ActionGroup.Match, "interact", "Claim", "Beside the kneeling Smith"),
            new ActionInfo(GameAction.Ping, ActionGroup.Match, "ping", "Ping", "Show your team something"),
            new ActionInfo(GameAction.Table, ActionGroup.Match, "table", "Table", "All six heroes, as long as you hold it"),
            new ActionInfo(GameAction.ChooseLeft, ActionGroup.Match, "choose-left", "Left choice", "The left one of two cards. While you claim the Smith: his rams go up"),
            new ActionInfo(GameAction.ChooseRight, ActionGroup.Match, "choose-right", "Right choice", "The right one of two cards. While you claim the Smith: his rams go down"),
        };

        public static ActionInfo Of(GameAction action) => All[(int)action];
    }

    /// <summary>What a player is used to.</summary>
    public enum KeyPreset
    {
        League,
        Dota,
        Heroes,

        /// <summary>None of the others: he has changed something.</summary>
        Own,
    }

    public enum KeyResult
    {
        Done,

        /// <summary>Another action has that key. Nothing has changed.</summary>
        Clash,

        /// <summary>No action can have it: <see cref="KeyNames.WhyNot"/>.</summary>
        Refused,
    }

    /// <summary>What to do about a clash.</summary>
    public enum ClashAnswer
    {
        /// <summary>Change nothing and say who has it.</summary>
        Ask,

        /// <summary>The other one gets the key that was here before. If there was none, it only loses its own.</summary>
        Swap,
    }

    /// <summary>
    /// Which key does what: up to two for each action, and no key for two actions, ever. So nobody who reads it has to think about clashes.
    /// </summary>
    public sealed class KeySet
    {
        public const int Places = 2;

        private static readonly int Actions = ActionInfo.All.Count;
        private readonly GameKey[] keys = new GameKey[Actions * Places];

        public KeySet(KeyPreset preset = KeyPreset.League) => Reset(preset);

        /// <summary>Goes up with every change.</summary>
        public int Version { get; private set; }

        public GameKey Of(GameAction action, int place) => keys[At(action, place)];

        public bool HasKey(GameAction action) => Of(action, 0) != GameKey.None || Of(action, 1) != GameKey.None;

        public int WithoutKey
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Actions; i++) if (!HasKey((GameAction)i)) count++;
                return count;
            }
        }

        /// <summary>Who has this key. Null for nobody.</summary>
        public GameAction? ActionOf(GameKey key)
        {
            int at = key == GameKey.None ? -1 : Array.IndexOf(keys, key);
            return at < 0 ? (GameAction?)null : (GameAction)(at / Places);
        }

        /// <summary>Gives a key to an action. If another one has it, that one is named and it depends on the answer.</summary>
        public KeyResult Set(GameAction action, int place, GameKey key, out GameAction other, ClashAnswer answer = ClashAnswer.Ask)
        {
            other = action;
            if (key == GameKey.None || KeyNames.WhyNot(key) != null) return KeyResult.Refused;
            int here = At(action, place), there = Array.IndexOf(keys, key);
            if (there == here) return KeyResult.Done;
            if (there >= 0)
            {
                other = (GameAction)(there / Places);
                if (other != action && answer == ClashAnswer.Ask) return KeyResult.Clash;
                keys[there] = keys[here]; // of the same action: its two keys change places
            }
            keys[here] = key;
            Version++;
            return KeyResult.Done;
        }

        public void Clear(GameAction action, int place)
        {
            if (Of(action, place) == GameKey.None) return;
            keys[At(action, place)] = GameKey.None;
            Version++;
        }

        public void Reset(KeyPreset preset)
        {
            GameKey[] all = PresetOf(preset);
            Array.Copy(all, keys, keys.Length);
            Version++;
        }

        /// <summary>The set these keys are, or <see cref="KeyPreset.Own"/>.</summary>
        public KeyPreset Preset
        {
            get
            {
                for (var preset = KeyPreset.League; preset < KeyPreset.Own; preset++) if (Is(PresetOf(preset))) return preset;
                return KeyPreset.Own;
            }
        }

        private bool Is(GameKey[] others)
        {
            for (int i = 0; i < keys.Length; i++) if (keys[i] != others[i]) return false;
            return true;
        }

        /// <summary>For reading a file: nothing has a key.</summary>
        internal void ClearAll()
        {
            Array.Clear(keys, 0, keys.Length);
            Version++;
        }

        // ---- the ready-made sets ---------------------------------------------------------------------------------------------------------

        /// <summary>The key that an action has in a set.</summary>
        public static GameKey PresetKey(KeyPreset preset, GameAction action, int place) => PresetOf(preset)[At(action, place)];

        private static readonly GameKey[] League = Make(
            (GameAction.Move, GameKey.MouseRight), (GameAction.AttackMove, GameKey.A), (GameAction.Stop, GameKey.S), (GameAction.Hold, GameKey.H),
            (GameAction.Q, GameKey.Q), (GameAction.W, GameKey.W), (GameAction.E, GameKey.E), (GameAction.R, GameKey.R),
            (GameAction.Centre, GameKey.Space), (GameAction.Follow, GameKey.Y),
            (GameAction.LookUp, GameKey.UpArrow), (GameAction.LookDown, GameKey.DownArrow), (GameAction.LookLeft, GameKey.LeftArrow), (GameAction.LookRight, GameKey.RightArrow),
            (GameAction.Recall, GameKey.B), (GameAction.Interact, GameKey.F), (GameAction.Ping, GameKey.G),
            (GameAction.Table, GameKey.Tab), (GameAction.Table, GameKey.O), (GameAction.Shop, GameKey.P), (GameAction.BuyNext, GameKey.V),
            (GameAction.ChooseLeft, GameKey.Digit1), (GameAction.ChooseRight, GameKey.Digit2),
            (GameAction.TakeBack, GameKey.Z), (GameAction.Sell, GameKey.X), (GameAction.Sell, GameKey.Delete));

        // What differs. Everything else is as in League.
        private static readonly GameKey[] Dota = Make(League,
            (GameAction.Centre, GameKey.F1), (GameAction.Follow, GameKey.L), (GameAction.Recall, GameKey.T), (GameAction.Table, GameKey.Backquote), (GameAction.Shop, GameKey.F4),
            (GameAction.BuyNext, GameKey.F5));

        private static readonly GameKey[] Heroes = Make(League, (GameAction.Follow, GameKey.L), (GameAction.Table, GameKey.Tab));

        private static GameKey[] PresetOf(KeyPreset preset)
        {
            switch (preset)
            {
                case KeyPreset.League: return League;
                case KeyPreset.Dota: return Dota;
                case KeyPreset.Heroes: return Heroes;
                default: throw new ArgumentOutOfRangeException(nameof(preset));
            }
        }

        private static GameKey[] Make(params (GameAction Action, GameKey Key)[] pairs) => Make(new GameKey[Actions * Places], pairs);

        private static GameKey[] Make(GameKey[] from, params (GameAction Action, GameKey Key)[] pairs)
        {
            var all = (GameKey[])from.Clone();
            // An action that is named here has only the keys that are named here.
            foreach (var pair in pairs) all[At(pair.Action, 0)] = all[At(pair.Action, 1)] = GameKey.None;
            foreach (var pair in pairs) all[At(pair.Action, all[At(pair.Action, 0)] == GameKey.None ? 0 : 1)] = pair.Key;
            return all;
        }

        private static int At(GameAction action, int place) =>
            place < 0 || place >= Places ? throw new ArgumentOutOfRangeException(nameof(place)) : (int)action * Places + place;
    }
}
