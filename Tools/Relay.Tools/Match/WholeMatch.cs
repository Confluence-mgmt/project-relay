using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>Three bots who play together, whatever side they are on.</summary>
    public sealed class BotCrewSheet
    {
        /// <param name="name">Their random numbers follow it, so the same crew plays the same on the other side.</param>
        /// <param name="heroes">Solo, jungle, carry. Null for three Jinwoos.</param>
        /// <param name="specs">For each of them. Null for one of his own.</param>
        public BotCrewSheet(string name, BotSkill skill, IReadOnlyList<HeroSheet>? heroes = null, IReadOnlyList<ChoiceNode?>? specs = null)
        {
            Name = name;
            Skill = skill;
            Heroes = heroes ?? Enumerable.Repeat(HeroSheet.Jinwoo, 3).ToArray();
            Specs = specs ?? new ChoiceNode?[3];
            if (Heroes.Count != 3) throw new ArgumentException("A crew is three heroes.", nameof(heroes));
        }

        public string Name { get; }
        public BotSkill Skill { get; }
        public IReadOnlyList<HeroSheet> Heroes { get; }
        public IReadOnlyList<ChoiceNode?> Specs { get; }
    }

    /// <summary>A hero and what to call it. New ones go into <see cref="All"/>, and nothing else changes here.</summary>
    public sealed class HeroSheet
    {
        public static readonly HeroSheet Jinwoo = new HeroSheet("jinwoo", JinwooKit.Hero);

        public static readonly HeroSheet Braum = new HeroSheet("braum", BraumKit.Hero);

        public static readonly HeroSheet Kite = new HeroSheet("kite", KiteKit.Hero);

        public static readonly HeroSheet Vex = new HeroSheet("vex", VexKit.Hero);

        public static readonly HeroSheet Mira = new HeroSheet("mira", MiraKit.Hero);

        public static readonly IReadOnlyList<HeroSheet> All = new[] { Jinwoo, Braum, Kite, Vex, Mira };

        public HeroSheet(string name, HeroDef def)
        {
            Name = name;
            Def = def;
        }

        public string Name { get; }
        public HeroDef Def { get; }

        /// <summary>Three names with commas: solo, jungle, carry. Null when that is not what it says.</summary>
        public static IReadOnlyList<HeroSheet>? Three(string names)
        {
            var found = names.Split(',').Select(name => All.FirstOrDefault(h => h.Name == name)).OfType<HeroSheet>().ToArray();
            return found.Length == 3 && names.Split(',').Length == 3 ? found : null;
        }
    }

    /// <summary>One whole match of six bots on the full map, and what is worth knowing about it.</summary>
    public static class WholeMatch
    {
        public const int Minute = 60 * Simulation.TicksPerSecond;

        /// <param name="isSwapped">The same match with the sides swapped: each hero has the luck that his twin had on the other side.</param>
        public static MatchRecord Play(ulong seed, BotCrewSheet blue, BotCrewSheet red, Action<Simulation, TickData>? watch = null, bool isSwapped = false)
        {
            var map = MatchMaps.FullCrossroads.Map;
            var crews = new[] { blue, red };
            var stages = isSwapped ? new StageSet { Combat = new SwappedLuck() } : new StageSet();
            var simulation = new Simulation(new WorldState(seed, crews.SelectMany(c => c.Heroes).Select(h => h.Def).ToArray()), stages, map);
            var bots = new MatchBots(map, Enumerable.Range(0, WorldState.SeatCount).Select(seat =>
                new BotPlayer(seat, MatchBots.RoleOf(seat), crews[seat / 3].Skill, seed, $"{crews[seat / 3].Name}-{seat % 3}", plan: crews[seat / 3].Specs[seat % 3])).ToArray());
            var counter = new MatchCounter();
            var world = simulation.World;

            while (!world.IsOver)
            {
                // The rules end every match at 16:00. This is for the day when they do not.
                if (world.Tick > MatchClock.DrawTick) throw new InvalidOperationException($"Match {seed} does not end.");
                var orders = bots.Think(world);
                var tick = simulation.Step(orders);
                counter.Add(world, tick, orders, bots);
                watch?.Invoke(simulation, tick);
            }
            return counter.Close(world, seed, crews);
        }

        private sealed class SwappedLuck : CombatStage
        {
            protected override int DiceOf(HeroState hero) => EntityIds.FirstHero + (hero.Seat + 3) % WorldState.SeatCount;
        }
    }
}
