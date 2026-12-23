## T-090 The attacker steps after him

**User:** My fighter follows with his body when he swings, so my fist lands where I see it land.

**Lane:** serial

**Machine:** cloud

**Spec:** 05, 11, 32, RULINGS R47, R64, R98

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Tests/Relay.Sim.Tests/Combat/**`, `Tools/Relay.Tools/Matrix/**`, `docs/design/MATRIX.md`

**Stays out of:** Camps, gold, hero numbers, Unity

**Blocked by:** T-068, T-082, T-087

**Good to know:** from the review of T-082. With 2.0 m of reach past the reach, 7% of all blows land beyond 3 m, a third of Braum's on Kite. If a melee hero keeps walking after a hero target during the windup while that one is out of reach, and the grace shrinks to about 0.5 m, no blow lands beyond 3 m, blows through walls halve, and 3v3 stays at 45 / 48 / 56. `Nobody_walks_out_of_a_fist` must still hold. The client predicts the same step. A step must never carry him under a gate or into a wall against his will: Stop and Hold still stand still.

**Done when:**
1. The step, and the smallest grace with which nobody just walks out. → `AttackReachTests`
2. No blow lands beyond 3 m in 40,000 3v3 fights without a dash. → the ticket's report
3. Prediction without new snaps, matrix clean, duels and 3v3 before and after. → `PredictionTests`, `docs/design/MATRIX.md`

**Must-hold:** none
