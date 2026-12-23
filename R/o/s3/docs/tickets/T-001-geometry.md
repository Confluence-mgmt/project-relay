## T-001 Whole-number geometry

**User:** Moves and hits land in the same place on every machine.

**Lane:** parallel

**Machine:** cloud

**Spec:** 05 (units, distances), 34 (integer arithmetic, fixed aim tables), 38 (distance tests include equality)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Math/**`, `Tests/Relay.Sim.Tests/Math/**`

**Stays out of:** Everything else in Sim

**Blocked by:** none

**Done when:**
1. `Vec2` holds X and Y in whole millimetres, with add, subtract, dot, squared length as `long`, and a whole-number square root that rounds down. → `Vec2Tests.Square_root_is_exact_floor` (every perfect square plus and minus one, up to map size squared)
2. A normalized direction from any non-zero vector, with a fixed scale named in one constant. Length error is at most 1 part in 10,000. → `DirectionTests.Length_is_within_tolerance`
3. Moving N mm along a direction rounds to the nearest mm, ties away from zero, and is mirror-exact: the result for -x is the negative of the result for x. → `DirectionTests.Mirrored_moves_are_mirror_exact`
4. `WithinHalfAngle(facing, toTarget, degrees)` includes the boundary: true at 60°, false at 61° for a 60° half angle, on both sides. → `AngleTests.Sixty_in_sixty_one_out`
5. `InRange(a, b, rangeMm)` includes equality and cannot overflow anywhere on the map. → `RangeTests.Edge_of_range_counts`
6. A moving circle against a still circle returns the time of impact as an exact fraction that sorts the same way every time. → `SweepTests.Earlier_hit_sorts_first`, `SweepTests.Touching_counts_as_a_hit`

**Must-hold:** 2
