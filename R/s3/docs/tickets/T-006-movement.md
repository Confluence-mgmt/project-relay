## T-006 Moving and bumping

**User:** Right-click and the hero walks there smoothly.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04 (move, stop, hold), 05 (radius, even separation, normalized diagonals), 06 (map bounds only), RULINGS R9

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Movement/**`, `Tests/Relay.Sim.Tests/Movement/**`

**Stays out of:** Navigation around walls (Phase 2), Combat

**Blocked by:** T-004

**Good to know:** `Direction.Offset` returns the unit it is given. Pass thirtieths of a millimetre and carry the remainder. Rounding to whole millimetres every tick drifts on diagonals. Keep the remainder when a new move order arrives, or a player who clicks every tick walks slower. A dead hero's body does not push the living.

**Done when:**
1. At 5.5 m/s, 30 ticks along an axis move exactly 5500 mm, and 300 ticks move 55,000. The remainder is part of the checksum. → `MovementTests.One_second_is_exact`
2. A diagonal is not faster: 30 ticks cover 5500 mm, plus or minus 2 mm. → `MovementTests.Diagonal_speed`
3. The hero stops exactly on the point and does not shake. → `MovementTests.Arrives_exactly`
4. Stop and hold end movement on the same tick. A new move replaces the old one. → `MovementTests.Stop_and_replace`
5. Two heroes never overlap after a tick, and separate evenly. The same setup mirrored gives the mirrored result. → `MovementTests.Separation_is_even_and_mirrored`
6. Nobody leaves the map bounds. → `MovementTests.Stays_in_bounds`
7. A dead hero does not move. → `MovementTests.Dead_heroes_stay`

**Must-hold:** 2
