## T-022 The Crossroads map

**User:** The real map: two roads, the jungle, six camps and the pit.

**Lane:** serial

**Machine:** cloud

**Spec:** 06, 32 (direct paths from the fountain), 38 (world rules), RULINGS R10, R11 and R13, test T01

**Owns:** `Game/Packages/com.relay.core/Runtime/Content/Map/**`, `Tests/Relay.Content.Tests/Map/**`, `Tools/Relay.Tools/MapPage/**`, `Tests/Relay.Tools.Tests/MapPage/**`

**Stays out of:** Navigation (T-020), Movement

**Blocked by:** T-020

**Good to know:** draw the ground as it looks. `NavGrid` works out where a hero's body fits. A gap must be 1.25 m wide to be used. Centre the grid on x = 0. A map-sized grid takes 0.2 to 0.4 s to build, so prepare the versions with fallen gates ahead of a match, never inside a tick.

**Done when:**
1. The map is built from section 06's coordinates only, and the east half is the exact mirror of the west. → `MapTests.East_mirrors_west`
2. T01: six spawns, six camps, four gates, two cores, and a route for a 500 mm hero from every spawn to every objective. → `MapTests.T01_everything_is_reachable`
3. Gates and cores block walking, and a route exists around each gate. → `MapTests.Structures_block_with_a_way_around`
4. Fountain to camp 1 and camp 1 to camp 2 are measured along the real route for both teams and printed beside section 38's figures. A mismatch goes in the pull request. → `MapTests.Reference_distances`
5. `relay-tools map-page <out.html>` draws the map with names and a one-metre scale, readable on a phone. → `MapPageTests.Is_self_contained`

**Must-hold:** 2
