## T-052 The jungle comes alive

**User:** Six camps stand in the jungle, fight back, chase, give up and come back.

**Lane:** parallel

**Machine:** cloud

**Spec:** 09, 32, 38

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Camps/**`, `Game/Packages/com.relay.core/Runtime/Sim/Camps/**`, `Tests/Relay.Sim.Tests/Camps/**`

**Stays out of:** Lanes, gold, server, Unity

**Blocked by:** T-050

**Good to know:** connect `Sim/Camps`. Check `IsHere` before `Hit`. A returning camp must not be blocked by a hero standing on its home. Test the real sidestep of Ember's bolt.

**Done when:**
1. Jinwoo clears a full first route in the real loop within the times of section 09. → `CampsAliveTests.First_route`
2. Each attack hits, can be avoided and can be blocked as the spec says. → `CampsAliveTests.Attacks_can_be_avoided`
3. Leash, walking home and healing work around walls and people. → `CampsAliveTests.Goes_home`
4. Each team knows only the timers it saw. → `CampsAliveTests.Timers_are_earned`

**Must-hold:** 2
