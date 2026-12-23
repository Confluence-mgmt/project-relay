## T-082 A punch reaches who walks away

**User:** I catch someone, I punch, it lands. He cannot shrug off every fist by simply walking on.

**Lane:** serial

**Machine:** cloud

**Spec:** 04, 05, 32, 37, RULINGS R25, R47, R62, R73

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Tests/Relay.Sim.Tests/Combat/**`, `Tools/Relay.Tools/Matrix/**`, `docs/design/MATRIX.md`

**Stays out of:** Camps, gold, Kite's own numbers

**Blocked by:** T-064

**Good to know:** found by the matrix with Kite. Jinwoo's and Braum's basics never hit a Kite who walks off, not even from touching: he stands 9 ticks, she walks 1.8 m, and a blow may land only 0.25 m past its reach (`ReleaseGraceMm`). Dota's 250 belongs to a reach of 150. With 1.0 m Braum goes from 1 to 11 wins in 100 against her, Jinwoo from 40 to 69. How do League and Dota do it exactly? Minions use the same number and need their own decision, so last hits and lane fights do not change by accident.

**Done when:**
1. The rule League uses, with source, cut to our sizes, for heroes. Minions, gates and camps decided separately. → `AttackReachTests`
2. The matrix line "nobody's fist reaches someone who walks away" is gone, no new jank. → `docs/design/MATRIX.md`
3. Duels and 3v3 bot fights before and after for all three heroes, both sides swapped. No hero above 60 in 100 on average in 3v3. → the ticket's report

**Must-hold:** none
