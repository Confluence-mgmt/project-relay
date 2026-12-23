## T-031 The shortest real walk

**User:** A hero sent across the map takes the shortest way, not one that only looks short on the grid.

**Lane:** parallel

**Machine:** cloud

**Spec:** 06 (grid, no corner cutting, tie order), RULINGS R15

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Navigation/**`, `Tests/Relay.Sim.Tests/Navigation/**`, `Tests/Relay.Content.Tests/Routes/**`

**Stays out of:** The map (T-022), Movement (T-028)

**Blocked by:** T-020, T-022

**Good to know:** the search is shortest in eight-way steps and is smoothed afterwards. On the real map that gave 78.7 m from the fountain to (0,26) by road, when 74.8 m through camp 1 exists, and made camp 1 1.15 m further than camp 3, though the map is the same north and south.

**Done when:**
1. On the real map, the walked length is within 1% of the true shortest walk for a 500 mm body, for 2,000 random pairs and for every spawn to every objective. The true length comes from a separate slow method in the test. → `RouteLengthTests.Within_one_percent`
2. Camp 1 and camp 3 are equally far from the fountain, within 1%. → `RouteLengthTests.North_and_south_agree`
3. Both teams still walk exactly mirrored routes (R15). → `PathTests.The_other_side_walks_the_exact_mirror`
4. No corner is cut and every leg keeps clearance, as before. → `PathTests.Smoothing_keeps_clearance`
5. The longest route on the real map still averages under 2 ms, with nothing allocated per search after the first. Work done once per map version is measured and in the test's output. → `PathTests.Fast_enough_for_six_heroes`
6. If section 06's plain grid rule makes 1 impossible, stop, show why with numbers, and propose the ruling needed.

**Must-hold:** 2
