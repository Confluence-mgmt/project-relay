using System;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>Who a hero is. The numbers go over the wire: a new hero gets the next one, and no number is ever used twice.</summary>
    public enum HeroKind : byte
    {
        Jinwoo = 1,
        Braum = 2,
        Kite = 3,
        Sable = 4,
        Vex = 5,
        Mira = 6,
    }

    /// <summary>What belongs to the number of a hero. A new one has to be added here, and then every game and server that has it agrees.</summary>
    public static class HeroKinds
    {
        private static readonly (HeroKind Kind, HeroDef Real, HeroDef Practice)[] All =
        {
            (HeroKind.Jinwoo, JinwooKit.Hero, JinwooKit.Practice),
            (HeroKind.Braum, BraumKit.Hero, BraumKit.Practice),
            (HeroKind.Kite, KiteKit.Hero, KiteKit.Practice),
            (HeroKind.Sable, SableKit.Hero, SableKit.Practice),
            (HeroKind.Vex, VexKit.Hero, VexKit.Practice),
            (HeroKind.Mira, MiraKit.Hero, MiraKit.Practice),
        };

        /// <param name="kind">Also one from another version of the game.</param>
        /// <param name="isPractice">With the ultimate from the start, for those who have such a kit.</param>
        /// <returns>Null for a hero this game does not know.</returns>
        public static HeroDef? DefOf(HeroKind kind, bool isPractice)
        {
            foreach (var hero in All)
                if (hero.Kind == kind) return isPractice ? hero.Practice : hero.Real;
            return null;
        }

        /// <summary>With or without a spec. Null for a kit that no hero has, such as one that a test made up.</summary>
        public static HeroKind? Of(HeroDef def)
        {
            var plain = SpecKits.PlainOf(def);
            foreach (var hero in All)
                if (hero.Real == plain || hero.Practice == plain) return hero.Kind;
            return null;
        }

        /// <summary>By the name a person types, whatever its case. Null for none.</summary>
        public static HeroKind? Named(string name)
        {
            foreach (var hero in All)
                if (string.Equals(hero.Kind.ToString(), name, StringComparison.OrdinalIgnoreCase)) return hero.Kind;
            return null;
        }
    }
}
