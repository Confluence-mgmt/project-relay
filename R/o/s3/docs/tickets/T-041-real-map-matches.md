## T-041 Real matches are played on the real map

**User:** A match from the server has Crossroads' walls, forest and brush, and its replay plays back the same.

**Lane:** serial

**Machine:** cloud

**Spec:** 06, 23 (replay), RULINGS R13 to R15

**Owns:** `Server/Relay.Server/**`, `Tests/Relay.Server.Tests/**`, `Tools/Relay.Tools/**`, `Tests/Relay.Tools.Tests/**`, `Game/Packages/com.relay.core/Runtime/Content/Map/**`, `Tests/Relay.Content.Tests/Map/**`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/**`, `Tests/Relay.Sim.Tests/Replay/**`

**Stays out of:** the rules themselves (Sim outside Replay), wire format, what each player may see (T-029)

**Blocked by:** T-028, T-037

**Good to know:** from the T-028 review: `MatchHost` makes its `Simulation` without a map, and nothing builds the grids. `MatchMap` takes finished grids and is shared by all matches. A grid takes about 0.5 s in debug, 16 gate states about 10 s per body size, so build once at server start and never during a match. Only hero bodies (500 mm) walk today; minions (350 mm) come later. Gates cannot fall yet, so say in the report what starting all 16 states costs and keep tests quick, for example by sharing one map. These build a simulation without a map and must get it: `ReplayRecorder` (playing up to a crash, and the crash itself), `ReplayVerifier.Verify`, the default constructor of `ReplayPlayer`. Sim may not use Content, so the replay names its map and the caller supplies it. An unknown name is a clear refusal, never a wrong verdict. A change to the file needs a new `FormatVersion`. The duel bots walk straight at each other on open ground today. On the real map they start at their fountains.

**Done when:**
1. A match from `MatchHost` with default settings runs on Crossroads: a hero ordered through a wall walks around it. → `MapMatchTests.Walls_are_real`
2. The map is built once, before the first tick, and two matches share it. → `MapMatchTests.Built_once_and_shared`
3. A replay names its map, verifies on it, and a replay with an unknown map is refused with a clear message. → `ReplayMapTests.The_map_is_part_of_the_replay`
4. A crash on the real map still saves a replay that verifies, with the right crash verdict. → `ReplayMapTests.A_crash_on_the_map`
5. Two duel programs meet on the real map, fight with every button, and both agree with the server. → `DuelTests.A_duel_on_the_real_map`
6. The replay page plays such a match and shows the walls and brush. → `ReplayPageTests.Shows_the_map`

**Must-hold:** 2, 3, 5
