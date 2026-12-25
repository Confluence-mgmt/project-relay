export PATH="$HOME/.dotnet:$PATH"; set -e
cat > Tests/Relay.Tools.Tests/Playtest/PeopleProbe.cs <<'EOF_P'
using Relay.Sim;
using Relay.Tools.Playtest;
using Xunit.Abstractions;
namespace Relay.Tools.Tests.Playtests
{
    public class PeopleProbe(ITestOutputHelper o)
    {
        [Theory] [InlineData("team-beginner", 200)] [InlineData("team-regular", 60)]
        public void Play(string name, int count)
        {
            var table = Table.All(HeroSheet.All).Single(t => t.Name == name);
            var r = Enumerable.Range(9_800, count).AsParallel().Select(seed => table.Play(seed, new PersonProfile())).ToArray();
            o.WriteLine($"RESULT {name} {count}: won {r.Count(x => x.Winner == Team.Blue)}, first 24 {r.Take(24).Count(x => x.Winner == Team.Blue)}, lost {r.Count(x => x.Winner == Team.Red)}, kills {r.Sum(x => x.Kills.Take(3).Sum())}, deaths {r.Sum(x => Enumerable.Range(0, 3).Sum(x.DeathsOf))}, minutes {r.Average(x => x.Ticks) / 1800.0:0.0}");
        }
    }
}
EOF_P
cat > /tmp/oldkit.cs <<'EOF_K'
namespace Relay.Sim
{
    /// <summary>
    /// Kite's numbers before any skill tree choice (SPEC sections 08, 11, 14, 37 and 38), in ticks, millimetres and basis points. Like
    /// the other heroes, Kite is nothing but numbers.
    /// </summary>
    public static class KiteKit
    {
        /// <summary>For a real match: Rail comes with level 3.</summary>
        public static readonly HeroDef Hero = WithUltimateFrom(StatTable.UltimateLevel);

        /// <summary>For tests and practice: the same hero with Rail from the start.</summary>
        public static readonly HeroDef Practice = WithUltimateFrom(1);

        private static HeroDef WithUltimateFrom(int level) => HeroDef.With(StatTable.Kite, radiusMm: 500, projectileSpeedMmPerSec: 22_000,

            // Thread: through everyone in the way, minions and camps too. The first one takes the most.
            q: new AbilityDef(cooldownTicks: 180, controlTick: 12,
                shot: new ShotDef(releaseTick: 6, damage: 145, widthMm: 1_000, rangeMm: 10_000, speedMmPerSec: 20_000, pierces: true, executeBelowBp: 0,
                    laterDamage: 95, hitsMinionsAndCamps: true, amount: AmountId.ThreadFirst, laterAmount: AmountId.ThreadLater)),

            // Turn: a block brings no damage, but 25% more speed for a second.
            w: new AbilityDef(cooldownTicks: 330, controlTick: 0,
                guard: new GuardDef(windowTicks: 6, halfAngleDegrees: 60, haste: new HasteDef(bonusBp: 2_500, ticks: 30))),

            // Vault: then the usual recovery of 5 ticks. The next basic may start up to 2 s after the landing with 1 m more.
            e: new AbilityDef(cooldownTicks: 300, controlTick: 13,
                dash: new DashDef(firstTick: 0, ticks: 8, distanceMm: 3_800),
                nextBasic: new NextBasicDef(ticks: 8 + 60, moreRangeMm: 1_000)),

            // Rail: 0.8 s of aiming, during which everyone sees the line. It ends at the first enemy, whoever that is.
            r: new AbilityDef(cooldownTicks: 1_500, controlTick: 30,
                shot: new ShotDef(releaseTick: 24, damage: 310, widthMm: 1_000, rangeMm: 14_000, speedMmPerSec: 20_000, pierces: false, executeBelowBp: 0,
                    hitsMinionsAndCamps: true, amount: AmountId.Rail),
                fromLevel: level));
    }
}
EOF_K
OLD=1
[ "$OLD" != 1 ] || cp /tmp/oldkit.cs Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs
echo "variant OLD=$OLD"
dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~PeopleProbe" --logger "console;verbosity=detailed" 2>&1 | grep "RESULT\|error CS\|Failed\|Passed!" || true
