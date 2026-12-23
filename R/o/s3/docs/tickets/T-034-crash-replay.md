## T-034 A crashed match still saves a good replay

**User:** If the rules ever crash in the middle of a match, the saved replay is still valid up to the last whole tick, so the crash can be studied.

**Lane:** parallel

**Machine:** cloud

**Spec:** 23, 24

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Replay/ReplayRecorder.cs`, `Tests/Relay.Sim.Tests/Replay/RecorderFaultTests.cs`

**Stays out of:** Replay format, tick loop, server

**Blocked by:** T-011

**Good to know:** when a tick throws after HP has changed, `ToReplay` takes its last checksum from the half-changed world, so the replay verifies as different.

**Done when:**
1. After a tick throws part-way, `ToReplay` ends at the last whole tick and verifies as a match. → `RecorderFaultTests.Ends_at_the_last_whole_tick`
2. The commands of the tick that failed are kept where a developer can get them, without making the replay invalid. → `RecorderFaultTests.Failing_commands_are_available`
3. The recorder refuses to continue after a fault. → `RecorderFaultTests.No_steps_after_a_fault`
4. Recording costs no measurable extra time per tick: the time for 10,000 ticks before and after is in the pull request.

**Must-hold:** 2
