## T-045 The map is ready for falling gates and minions

**User:** A gate can fall in the middle of a match, and a crowd can walk, without a hitch.

**Lane:** serial

**Machine:** cloud

**Spec:** 06, 32 (lane navigation), 38 (world rules)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/World/MatchMap.cs`, `Tests/Relay.Sim.Tests/World/MatchMapTests.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Navigation/**`, `Tests/Relay.Sim.Tests/Navigation/**`, `Game/Packages/com.relay.core/Runtime/Content/Map/**`, `Tests/Relay.Content.Tests/Map/**`

**Stays out of:** Movement, Projectiles, Server, the shape of the map

**Blocked by:** T-041, T-042

**Good to know:** from T-041 and its review: only the state with all gates standing is built, so a fallen gate would index past it and crash. Each match makes its own route-search memory for every gate state: about 5 MB for 1, 81 MB for 16 (`MatchMap.NewTerrains`). One match only ever searches in one state at a time. `MapTerrain.StopsShot` looks at every square in the box around a shot's path, so a made-up replay with shots across the whole map takes minutes to verify. Walk only the squares along the line. 16 grids take about 10 s in debug and 38 MB per body size.

**Done when:**
1. Crossroads has all 16 gate states for 500 mm and 350 mm bodies. The time and memory for making them are in the test's output. → `MatchMapTests.Every_state_and_body`
2. A match with every state needs at most twice the working memory of a match with one. → `MatchMapTests.Little_memory_for_each_match`
3. Switching to another state builds and allocates nothing big during the match. → `MatchMapTests.A_gate_falls_without_a_hitch`
4. Stopping a shot gives the same answer as today for 10,000 random shots, and looks only at squares along its path. The squares are counted. → `MatchMapTests.Shots_look_only_along_their_path`
5. Tests stay quick: whoever does not need the other states does not wait for them. → `MatchMapTests.Made_only_when_asked`

**Must-hold:** 2
