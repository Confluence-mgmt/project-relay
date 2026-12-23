## T-053 Gold, ranks, death and return

**User:** Kills and last hits pay, ranks make you stronger, and you come back after dying.

**Lane:** parallel

**Machine:** cloud

**Spec:** 07 (respawn), 08, 32, 38, RULINGS R22 to R25

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Economy/**`, `Game/Packages/com.relay.core/Runtime/Sim/Match/**`, `Tests/Relay.Sim.Tests/Match/**`

**Stays out of:** Lanes and camps logic, server, Unity

**Blocked by:** T-050

**Good to know:** connect `Sim/Match`. Decide first how two killing blows on one tick are paid, so that no side has an edge. A hero that comes back must be marked as teleported (T-042 ruling).

**Done when:**
1. Every source of gold pays in the real loop, once, to the right people. → `EconomyAliveTests.Everything_pays_once`
2. Ranks raise damage and HP at once. → `EconomyAliveTests.Ranks_count`
3. Death, waiting time, return at the fountain and healing there. → `EconomyAliveTests.Death_and_return`
4. Swapping the teams swaps the result, also for blows on one tick. → `EconomyAliveTests.No_side_has_an_edge`

**Must-hold:** 2
