## T-055 A click never eats a skill, and punches from brush show you

**User:** Press a skill just before Q ends, keep clicking to move, and it still comes out. Nobody punches you unseen from a bush.

**Lane:** serial

**Machine:** cloud

**Spec:** 04 (input buffer), 06 (brush), RULINGS R14, R16, R33, R38, R39

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/Intake/**`, `Game/Packages/com.relay.core/Runtime/Sim/Movement/MovementStage.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, `Tests/Relay.Sim.Tests/Casting/**`, `Tests/Relay.Sim.Tests/Loop/**`, `Tests/Relay.Sim.Tests/Intake/**`

**Stays out of:** Abilities' numbers, map, protocol, server, Unity

**Blocked by:** T-046

**Good to know:** build on the T-046 branch until it is merged. T-050 works in Loop and World at the same time, so keep the change small. Check how League of Legends treats both cases before you build.

**Done when:**
1. A cast pressed in the last four ticks still starts after move and attack orders given later. → `KeptCastTests.A_click_keeps_the_waiting_cast`
2. Another cast replaces it. Stop, hold, stun and death clear it. → `KeptCastTests.What_clears_it`
3. A hero who starts Q in the open and walks into brush is revealed by each hit from there, for 1.5 s, and walls still hide him. → `BrushRevealTests.Each_hit_reveals`
4. A shot that leaves from brush reveals the shooter on that tick. → `BrushRevealTests.A_leaving_shot_reveals`
5. The mirrored match stays fair and random play still replays. → existing tests

**Must-hold:** 2
