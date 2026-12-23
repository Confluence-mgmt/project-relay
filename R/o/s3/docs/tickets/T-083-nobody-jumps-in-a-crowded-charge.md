## T-083 Nobody jumps in a crowded charge

**User:** In a scuffle of three nobody suddenly stands a metre further back.

**Lane:** serial

**Machine:** cloud

**Spec:** 05, 38, RULINGS R67, R69 to R71

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Movement/**`, `Game/Packages/com.relay.core/Runtime/Sim/Projectiles/**`, `Tests/Relay.Sim.Tests/Casting/**`, `Tests/Relay.Sim.Tests/Heroes/Kite/**`

**Stays out of:** Camps, combat numbers, protocol

**Blocked by:** T-064, T-068

**Good to know:** Braum touches a foe and presses E while a second enemy walks into him from the side: he jumps back by up to 1.1 m in one tick, someone who only stands there is pushed 0.1 m. `AtDashEnd` moves `StartTick` back, so `hasLeft` in `Dashes.cs` is always true; taking the tick before is not enough (15 of 24 cases still jump). From the second look at T-064. Two more things from there: `A_walking_minion_or_camp_is_met_on_its_way` does not catch its own break (a case that should: minion 200 mm ahead of the arrow and 828 mm beside its line, stepping 100 mm further aside), and the impact time of a dash hit has no test (T-060).

**Done when:**
1. A charge that starts in contact moves nobody further than plain separation would. → `CastingTests.A_charge_in_contact_does_not_jump`
2. 5,000 random scuffles of three on the real map: no jump above 200 mm in a tick that is not a dash. → the same class
3. The two weak tests catch their breaks. → `KiteTests`, `BraumTests`

**Must-hold:** none
