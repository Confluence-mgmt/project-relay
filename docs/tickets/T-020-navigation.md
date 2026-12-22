## T-020 Finding a way around walls

**User:** Click across the map and the hero walks around the forest, not into it.

**Lane:** parallel

**Machine:** cloud

**Spec:** 05 (integers), 06 (grid, eight-way search, no corner cutting, tie order), 38 (nearest legal point)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Navigation/**`, `Tests/Relay.Sim.Tests/Navigation/**`

**Stays out of:** Movement (T-028), the real map (T-022)

**Blocked by:** none

**Done when:**
1. `NavGrid` holds a 250 mm walkable mask with an origin and size, converts positions to cells and back, and is immutable. → `NavGridTests.Cells_and_positions_agree`
2. The path is the shortest eight-way route with whole-number costs and never cuts a corner. Checked against a plain Dijkstra on 1,000 random grids. → `PathTests.Shortest_and_never_cuts_corners`
3. Equal routes are settled north first, then clockwise for west and counter-clockwise for east (RULINGS R15), every time. → `PathTests.Ties_go_north_then_clockwise`
4. Straight runs are smoothed only where a 500 mm hero fits the whole way. → `PathTests.Smoothing_keeps_clearance`
5. A blocked or outside goal becomes the nearest legal cell in the same tie order. No route at all gives a clear answer. → `PathTests.Blocked_goal_uses_nearest_legal`
6. The longest route on a map-sized grid takes under 2 ms on average in the check, and nothing is allocated per search after the first. The time is printed. → `PathTests.Fast_enough_for_six_heroes`

**Must-hold:** 2
