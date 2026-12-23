## T-103 Every press counts

**User:** I press a button in the middle of a fight and something happens, always.

**Lane:** serial

**Machine:** cloud

**Spec:** 04, 38, RULINGS R16, R38, R73, `docs/design/PLAYTEST.md` (branch `claude/T-098-playtest`)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Intake/**`, `Tests/Relay.Sim.Tests/Casting/**`, `Tests/Relay.Sim.Tests/Intake/**`

**Stays out of:** Smith, bots, Unity

**Blocked by:** T-092

**Good to know:** our playtest found that Q, E and R do nothing when pressed in the windup of a basic (R16), 11% of all presses in matches, and another 25% die in the hero's own running cast. In League the new order replaces the windup, and a press during a cast waits for its end. Look at how League, Dota and fighting games buffer, then decide: what replaces the windup, how long a press waits, which newer order clears it. A press that cannot work must say so at once (a sign on the button), never vanish.

**Done when:**
1. Q, E and R replace the windup of a basic, W as before. The blow that did not land has no cooldown. → `CastingTests.A_press_replaces_the_windup`
2. A press during the own cast waits and starts on the first tick it can, unless a newer order came. → `CastingTests.Kept_until_free`
3. The client predicts both without a correction. → `PredictionTests`
4. The playtest again, before and after: presses with no effect under 3% of all. → the pull request
5. Every pair in the matrix that changed is looked at. → `docs/design/MATRIX.md`

**Must-hold:** none
