## T-079 No minion stands still for good

**User:** Minions never get stuck in each other's faces, whatever happened at the gate before.

**Lane:** parallel

**Machine:** cloud

**Spec:** 07, RULINGS R50 to R52

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Lanes/**`, `Tests/Relay.Sim.Tests/Lanes/**`

**Stays out of:** Gold, camps, protocol

**Blocked by:** T-067

**Good to know:** two friendly minions with opposite sides stood face to face at their own gate long after a siege: (-47804, 23920) side -1 and (-47251, 23488) side 1. 3 of 600 harsh siege matches. Each counts the other as walking, so neither waits, and their pushes cancel out. Idea: a minion that has not moved for a while counts as standing. The siege test is `Siege` in the review of T-067.

**Done when:**
1. 600 siege matches with 0 to 3 enemies and 0 to 2 friends, new seeds: nobody held 2,500 ticks after the last hero left. → `LaneRulesTests.Nobody_stands_still_for_good`
2. Mirrored 15 minute matches stay mirrored. → `LanesAliveTests`

**Must-hold:** 2
