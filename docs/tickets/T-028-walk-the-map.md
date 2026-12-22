## T-028 Heroes walk the real map

**User:** Right-click anywhere on Crossroads and arrive.

**Lane:** serial

**Machine:** cloud

**Spec:** 04, 06, 32, 38 (world rules)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Movement/**`, `Tests/Relay.Sim.Tests/Movement/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Tests/Relay.Sim.Tests/Loop/**`

**Stays out of:** Navigation, Map

**Blocked by:** T-022, T-027

**Done when:**
1. Heroes follow a route around walls, forest and structures at exact speed. → `MapMovementTests.Walks_around`
2. Pushes, dashes and separation never leave a hero outside the walkable area. → `MapMovementTests.Always_on_walkable_ground`
3. A hero blocked by another finds a way or settles, and never shakes. → `MapMovementTests.No_shaking`
4. 10,000 ticks with six wandering heroes stay under the 33 ms tick by a wide margin. The time is printed. → `MapMovementTests.Fast_enough`

**Must-hold:** 2
