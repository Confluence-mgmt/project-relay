using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Tools.Matrix
{
    /// <summary>
    /// Three heroes that do not exist, to see beforehand what a roster of six costs in time and in verdicts. They have what the next real ones will
    /// have, as far as the rules know it today: a zone is a circle around himself that strikes again and again, a blink is a dash of
    /// one tick, and there is no heal, so the healer has a long block instead.
    /// </summary>
    public static class Rehearsal
    {
        private static readonly GuardDef Turn = new GuardDef(6, 60);

        private static readonly HeroDef Zoner = new HeroDef(1_050, 5_200, 500, new BasicAttackDef(70, 6_000, 28, 7, 18_000),
            q: new AbilityDef(180, 14, shot: new ShotDef(8, 120, 1_200, 9_000, 16_000, false, 0)),
            w: new AbilityDef(360, 50, strikes: new StrikeDef(6, 6, 8, 40, 3_500, 180, new HitStatus(StatusKind.Slow, 2_000, 12)), walkingBp: 6_000),
            e: new AbilityDef(330, 0, guard: Turn),
            r: new AbilityDef(1_500, 30, strikes: new StrikeDef(24, 1, 0, 280, 5_000, 180, new HitStatus(StatusKind.Stun, 0, 24))));

        private static readonly HeroDef Blinker = new HeroDef(1_000, 5_500, 500, new BasicAttackDef(90, 2_000, 28, 6, 0),
            q: new AbilityDef(150, 19, strikes: new StrikeDef(5, 2, 9, 90, 2_500, 45)),
            w: new AbilityDef(270, 0, guard: Turn),
            e: new AbilityDef(270, 5, dash: new DashDef(1, 1, 6_000)),
            r: new AbilityDef(1_350, 26, strikes: new StrikeDef(17, 1, 0, 260, 3_000, 60)));

        private static readonly HeroDef Healer = new HeroDef(1_150, 5_100, 500, new BasicAttackDef(62, 6_500, 30, 8, 16_000),
            q: new AbilityDef(210, 13, shot: new ShotDef(7, 90, 1_000, 8_500, 18_000, true, 0, 60)),
            w: new AbilityDef(420, 48, walkingBp: 8_000, guard: new GuardDef(48, 180, isHeld: true, laterTakenBp: 5_000)),
            e: new AbilityDef(300, 14, strikes: new StrikeDef(8, 1, 0, 60, 3_500, 60, new HitStatus(StatusKind.Stun, 0, 18))),
            r: new AbilityDef(1_800, 24, strikes: new StrikeDef(18, 1, 0, 150, 6_000, 180, new HitStatus(StatusKind.Slow, 4_000, 45))));

        public static readonly IReadOnlyList<MatrixHero> Six =
            Roster.All.Take(3).Concat(new[] { new MatrixHero("zoner", Zoner), new MatrixHero("blinker", Blinker), new MatrixHero("healer", Healer) }).ToList();
    }
}
