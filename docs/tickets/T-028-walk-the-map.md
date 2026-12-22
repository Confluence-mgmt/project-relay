## T-028 Heroes walk the real map

**User:** Right-click anywhere on Crossroads and arrive.

**Lane:** serial

**Machine:** cloud

**Spec:** 04, 06, 32, 38 (world rules)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Movement/**`, `Tests/Relay.Sim.Tests/Movement/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Tests/Relay.Sim.Tests/World/**`, `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Tests/Relay.Sim.Tests/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, `Tests/Relay.Sim.Tests/Loop/**`

**Stays out of:** Navigation, Map

**Blocked by:** T-022, T-027, T-031

**Good to know:** from T-027: `Simulation.Step` still makes `TickData` with `OpenTerrain`; nobody writes `BrushRevealEndTick` yet; a blocked dash tries again every tick, so set `DashStopped` in `MoveDashes`; `HeroEffects.Push` sets `DashStopped` even before R's slide has begun, which R21 forbids; the pinned checksums of T19 and `Random_play_replays` will change, and the second may need another seed. building one map version takes about 0.7 s in debug and much longer on a busy machine, so a grid must never be built during a match. Build the grids for all 16 gate states and both body sizes once at server start, share them between matches, and create each simulation's `PathFinder`s before the match too. When a gate falls, only switch by the `FallenGates` value. implement `ITerrain` for the real map, so dashes and shots stop at walls too. Set `BrushRevealEndTick` when an attack or cast starts in brush (RULINGS R14), using `SightMap.RevealEnd`. one map version takes about 0.6 s to make in debug, and all 16 gate states about 10 s per body size. Make them once when the server starts, never during a match. bump `RulesVersion.Current`. accept a leg of zero length. A hero pressed against a wall who clicks its own spot should stay put, not step to a cell centre. pass `MapSides.Of(hero.Team)` to every route search, and mirror any tie that movement settles itself (RULINGS R15). the T-006 review showed that `Separation.cs` can be about 80 lines shorter: push all living heroes apart, keep them in bounds, repeat until nobody overlaps, with a cap. It passed the same tests and 1.8 million random crowds. Use that. It also found that a move order can end up to 5 m short when another hero crosses the goal, and that two heroes pressed head-on can keep an order forever. Fix both here.

**Done when:**
1. Heroes follow a route around walls, forest and structures at exact speed. → `MapMovementTests.Walks_around`
2. Pushes, dashes and separation never leave a hero outside the walkable area. → `MapMovementTests.Always_on_walkable_ground`
3. A hero blocked by another finds a way or settles, and never shakes. → `MapMovementTests.No_shaking`
4. A dash ends when it meets a wall (section 38) and does not start again if the hero is pushed clear. → `MapMovementTests.Dash_ends_at_a_wall`
5. A move order ends only on arrival, or when the hero is held up by a chain of heroes that reaches the goal, or has made no progress for 30 ticks. → `MapMovementTests.Orders_end_for_a_reason`
6. 10,000 ticks with six wandering heroes stay under the 33 ms tick by a wide margin. The time is printed. → `MapMovementTests.Fast_enough`

**Must-hold:** 2
