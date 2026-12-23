## T-007 The basic attack

**User:** Click an enemy: the hero walks into range, winds up and hits.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04 (pursuit, cancel rule), 05 (damage formula, minimum 1), 11 (Jinwoo row, 0.25 m grace), 38 (attack timer, lethal hits), test T09

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Tests/Relay.Sim.Tests/Combat/**`

**Stays out of:** Movement, guards, projectiles and abilities (Phase 2)

**Blocked by:** T-004

**Done when:**
1. An attack started on tick 100 lands on tick 106, and the next can start on tick 130. → `BasicAttackTests.Windup_and_period`
2. Stopping before the hit means no damage and no timer. Moving after the hit does not undo it. This is T09. → `BasicAttackTests.T09_cancel_before_release`
3. Out of range asks for movement toward the target and does not attack. → `BasicAttackTests.Chases_into_range`
4. The hit rechecks range with 250 mm of grace. At range plus 250 it lands, at 251 it misses and still uses the period. → `BasicAttackTests.Whiff_uses_the_period`
5. Damage is floor(base × attacker × target multiplier), at least 1, worked out once. → `DamageTests.Floor_once_minimum_one`
6. Two heroes who land killing hits on the same tick both die. A dead target takes no more hits. → `BasicAttackTests.Same_tick_trade`
7. No friendly damage. → `BasicAttackTests.Allies_are_rejected`

**Must-hold:** 2, 3
