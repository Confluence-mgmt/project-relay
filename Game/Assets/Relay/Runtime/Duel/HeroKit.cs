using System.Collections.Generic;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>What belongs to a hero in the window: his kit and the words on his buttons.</summary>
    public static class HeroKit
    {
        /// <summary>Before the server has said who is who, and for a hero who has not.</summary>
        public static readonly HeroDef Guess = JinwooKit.Hero;

        private static readonly Dictionary<HeroKind, string[]> Names = new Dictionary<HeroKind, string[]>
        {
            [HeroKind.Jinwoo] = new[] { "Hundred Fists", "Perfect Counter", "Phantom Step", "Dragon Kick" },
            [HeroKind.Braum] = new[] { "Sweep", "Brace", "Shoulder", "Rampart" },
            [HeroKind.Kite] = new[] { "Thread", "Turn", "Vault", "Rail" },
            [HeroKind.Sable] = new[] { "Fracture", "Ward", "Glyph", "Eclipse" },
            [HeroKind.Vex] = new[] { "Twin Cut", "Shed", "Lunge", "Afterimage" },
            [HeroKind.Mira] = new[] { "Pulse", "Mend", "Beacon", "Resonance" },
        };

        /// <summary>With his spec: it changes how far, how fast and how often.</summary>
        public static HeroDef Of(MatchClient client, int heroId) => client.KitOf(heroId) ?? Guess;

        public static HeroKind KindOf(HeroDef kit) => HeroKinds.Of(kit) ?? HeroKind.Jinwoo;

        /// <summary>For the portrait, until there are pictures.</summary>
        public static string LetterOf(string hero) => hero switch { "Jinwoo" => "J", "Braum" => "B", "Kite" => "K", "Sable" => "S", "Vex" => "V", "Mira" => "M", _ => "?" };

        /// <summary>What is written on a button.</summary>
        public static string NameOf(HeroDef kit, AbilitySlot slot) => Names[KindOf(kit)][(int)slot];
    }
}
