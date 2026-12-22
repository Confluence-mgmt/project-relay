using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Tools.Matrix
{
    /// <summary>
    /// What fighting games print about every move, measured in the simulation and not worked out by hand. Ahead means: so many ticks
    /// earlier than the foe can this one act again after the hit.
    /// </summary>
    /// <param name="Number">Which of the hits of this button, from 1.</param>
    /// <param name="AlwaysThen">Other buttons of his that land before the foe can act, from every distance.</param>
    /// <param name="FromFarThen">The same, but only from the end of the reach.</param>
    /// <param name="FoeThen">Buttons of a foe that this very hit has just struck and that land before the attacker can act.</param>
    public sealed record HitRow(MatrixHero Hero, Press Press, int Number, int FirstTick, int LastTick, int Damage, int LeastAhead, int MostAhead,
        string AlwaysThen, string FromFarThen, string FoeThen)
    {
        /// <summary>For each hero with a guard: how far ahead the attacker is when this hit is blocked. Least and most, or null when it never is.</summary>
        public List<(string Hero, (int Least, int Most)? Ahead)> Blocked { get; } = new List<(string, (int, int)?)>();
    }

    /// <summary>Whether a guard can still be pressed after seeing the attack.</summary>
    /// <param name="LatestTick">The last press, counted from that of the attacker, that blocks the first hit.</param>
    /// <param name="Holes">Presses before the last hit that block nothing although hits are still to come.</param>
    public sealed record AnswerRow(MatrixHero Attacker, Press Press, MatrixHero Guard, Press GuardPress, int DistanceMm, int LatestTick, int Holes, int LatestAny, bool LandsAlone = true)
    {
        public bool CanReact => LatestTick >= Flags.ReactionTicks;
    }

    /// <summary>How near an attacker has to be so that at least one hit still lands on someone who just walks away from him.</summary>
    /// <param name="FurthestMm">By the foes in the order of the roster. 0 when it lands from nowhere, not even touching.</param>
    public sealed record ChaseRow(MatrixHero Hero, Press Press, IReadOnlyList<int> FurthestMm);

    public static class FrameData
    {
        public static List<ChaseRow> Chases(IReadOnlyList<MatrixHero> heroes)
        {
            const int step = 100;
            var rows = new List<ChaseRow>();
            foreach (var hero in heroes)
                foreach (var press in Press.Of(hero.Def).Where(p => p.Hits(hero.Def).Count > 0))
                    rows.Add(new ChaseRow(hero, press, heroes.Select(foe =>
                    {
                        int furthest = 0;
                        for (int d = hero.Def.RadiusMm + foe.Def.RadiusMm; d <= press.ReachMm(hero.Def) + 1_000; d += step)
                            if (Exchange.Play(hero, press, foe, null, new Scene(d, OtherWalk: Walk.Away), 0).Moments.Any(m => m.Kind == SimEventKind.Damage && m.Tick <= press.LengthTicks(hero.Def))) furthest = d;
                        return furthest;
                    }).ToList()));
            return rows;
        }

        public static List<HitRow> Hits(IReadOnlyList<MatrixHero> heroes)
        {
            var rows = new List<HitRow>();
            foreach (var hero in heroes)
                foreach (var press in Press.Of(hero.Def).Where(p => p.Hits(hero.Def).Count > 0))
                {
                    // Against someone who only stands, at every 200 mm of the reach. A dash hits at another moment from every place.
                    var foe = heroes[0];
                    var met = new Dictionary<int, List<(int Tick, int Damage, int Ahead, string Then)>>();
                    foreach (int distance in Places(hero, press, foe))
                    {
                        var e = Exchange.Play(hero, press, foe, null, new Scene(distance), 0);
                        var order = press.Hits(hero.Def).Select(h => h.Tick).ToList();
                        foreach (var m in e.Moments.Where(m => m.By == 0 && m.Kind == SimEventKind.Damage))
                        {
                            Frame self = e.Frames[0][m.Tick], other = e.Frames[1][m.Tick];
                            string then = string.Join(", ", Flags.FollowUps(e, 0, self, other.FreeAt).Select(f => f.Press.Name));
                            int number = order.Count == 1 ? 1 : order.IndexOf(m.Tick) + 1; // only strikes come more than once, on fixed ticks
                            if (!met.TryGetValue(number, out var list)) met[number] = list = new List<(int, int, int, string)>();
                            list.Add((m.Tick, m.Amount, other.FreeAt - self.FreeAt, then));
                        }
                    }
                    foreach (var (number, list) in met.OrderBy(p => p.Key))
                    {
                        string always = list.All(h => h.Then == list[0].Then) ? list[0].Then : "";
                        var row = new HitRow(hero, press, number, list.Min(h => h.Tick), list.Max(h => h.Tick), list[0].Damage, list.Min(h => h.Ahead), list.Max(h => h.Ahead),
                            always, always == "" ? list[^1].Then : "", number == press.Hits(hero.Def).Count ? AnswersOf(heroes, hero, press, number) : "he goes on hitting");
                        foreach (var guard in heroes)
                            foreach (var block in Press.Of(guard.Def).Where(p => p.AbilityOf(guard.Def)?.Guard != null))
                                row.Blocked.Add((guard.Id, Blocked(hero, press, guard, block, number)));
                        rows.Add(row);
                    }
                }
            return rows;
        }

        public static List<AnswerRow> Answers(IReadOnlyList<MatrixHero> heroes)
        {
            var rows = new List<AnswerRow>();
            foreach (var hero in heroes)
                foreach (var press in Press.Of(hero.Def).Where(p => p.Hits(hero.Def).Count > 0))
                    foreach (var guard in heroes)
                        foreach (var block in Press.Of(guard.Def).Where(p => p.AbilityOf(guard.Def)?.Guard != null))
                            foreach (int distance in new[] { Near, press.ReachMm(hero.Def) }.Distinct())
                            {
                                var alone = Exchange.Play(hero, press, guard, null, new Scene(distance), 0);
                                if (alone.Count(0, SimEventKind.Damage) == 0)
                                {
                                    rows.Add(new AnswerRow(hero, press, guard, block, distance, -1, 0, -1, LandsAlone: false));
                                    continue;
                                }
                                int first = alone.Moments.First(m => m.Kind == SimEventKind.Damage).Tick, last = alone.Moments.Last(m => m.Kind == SimEventKind.Damage).Tick;
                                var blocks = Enumerable.Range(0, last + 1).Where(d => Exchange.Play(hero, press, guard, block, new Scene(distance), d).Count(0, SimEventKind.Blocked) > 0).ToList();
                                var ofFirst = blocks.Where(d => d <= first).ToList();
                                rows.Add(new AnswerRow(hero, press, guard, block, distance, ofFirst.Count == 0 ? -1 : ofFirst[^1],
                                    last + 1 - blocks.Count - Math.Max(0, blocks.DefaultIfEmpty(0).Min()), blocks.Count == 0 ? -1 : blocks[^1]));
                            }
            return rows;
        }

        private const int Near = 1_800;

        private static string AnswersOf(IReadOnlyList<MatrixHero> heroes, MatrixHero hero, Press press, int number)
        {
            var all = new List<string>();
            foreach (var foe in heroes)
            {
                // From every place from which this hit lands.
                HashSet<string>? always = null;
                foreach (int distance in Places(hero, press, foe))
                {
                    var e = Exchange.Play(hero, press, foe, null, new Scene(distance), 0);
                    var hits = e.Moments.Where(m => m.By == 0 && m.Kind == SimEventKind.Damage).ToList();
                    if (hits.Count == 0) continue;
                    var names = Flags.FollowUps(e, 1, e.Frames[1][hits[^1].Tick], e.Frames[0][hits[^1].Tick].FreeAt).Select(f => f.Press.Name);
                    if (always == null) always = names.ToHashSet();
                    else always.IntersectWith(names);
                }
                if (always?.Count > 0) all.Add($"{foe.Id} {string.Join(", ", always)}");
            }
            return string.Join("; ", all);
        }

        private static (int, int)? Blocked(MatrixHero hero, Press press, MatrixHero guard, Press block, int number)
        {
            int least = int.MaxValue, most = int.MinValue;
            foreach (int distance in Places(hero, press, guard))
            {
                var alone = Exchange.Play(hero, press, guard, null, new Scene(distance), 0);
                var ticks = press.Hits(hero.Def).Select(h => h.Tick).ToList();
                var hits = alone.Moments.Where(m => m.By == 0 && m.Kind == SimEventKind.Damage && (ticks.Count == 1 || m.Tick == ticks[number - 1])).ToList();
                if (hits.Count == 0) continue;
                int tick = hits[0].Tick;
                for (int d = tick - block.AbilityOf(guard.Def)!.Guard!.Value.WindowTicks + 1; d <= tick; d++)
                {
                    var e = Exchange.Play(hero, press, guard, block, new Scene(distance), d);
                    int start = Math.Max(0, -d); // of the attack in this meeting
                    foreach (var m in e.Moments.Where(m => m.By == 0 && m.Kind == SimEventKind.Blocked && m.Tick - start == tick))
                    {
                        int ahead = e.Frames[1][m.Tick].FreeAt - e.Frames[0][m.Tick].FreeAt;
                        least = Math.Min(least, ahead);
                        most = Math.Max(most, ahead);
                    }
                }
            }
            return most == int.MinValue ? ((int, int)?)null : (least, most);
        }

        private static IEnumerable<int> Places(MatrixHero hero, Press press, MatrixHero foe)
        {
            int touching = hero.Def.RadiusMm + foe.Def.RadiusMm, reach = press.ReachMm(hero.Def);
            int step = reach > 7_000 ? 2_000 : 200;
            for (int d = touching; d < reach; d += step) yield return d;
            yield return reach;
        }
    }
}
