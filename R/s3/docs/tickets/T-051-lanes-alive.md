## T-051 The lanes come alive

**User:** Waves walk down both roads, fight each other, and gates and cores shoot and fall.

**Lane:** parallel

**Machine:** cloud

**Spec:** 07, 32, 38, test T13

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Lanes/**`, `Game/Packages/com.relay.core/Runtime/Sim/Lanes/**`, `Tests/Relay.Sim.Tests/Lanes/**`

**Stays out of:** Camps, gold, server, Unity

**Blocked by:** T-050

**Good to know:** connect `Sim/Lanes` and `WaveSchedule`. Server start must call `MatchMaps.Crossroads.Map.MakeAll()` before gates can fall.

**Done when:**
1. Waves appear on time, walk their road, pass their own gates, meet and fight, for a whole match without heroes, and the match stays mirrored. → `LanesAliveTests.A_match_without_heroes`
2. T13 in the real loop, with a gate that falls, opens the way and makes the core vulnerable. → `LanesAliveTests.T13_gate_then_core`
3. Minions help a hurt ally, give up chases and never walk into the jungle. → `LanesAliveTests.Minion_manners`
4. A tick with the fullest lanes stays under 3 ms on GitHub in a debug build. → `LanesAliveTests.Cheap_enough`

**Must-hold:** 2
