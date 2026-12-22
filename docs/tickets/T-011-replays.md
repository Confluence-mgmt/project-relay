## T-011 Record and verify a match

**User:** Any match can be saved and proven to play back the same.

**Lane:** serial

**Machine:** cloud

**Spec:** 23 (replay contents, first differing tick), 24 (missing build is reported as incompatible)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Replay/**`, `Tests/Relay.Sim.Tests/Replay/**`, `Tools/Relay.Tools/Replay/**`, `Tests/Relay.Tools.Tests/Replay/**`

**Stays out of:** The tick loop

**Blocked by:** T-010

**Good to know:** refused commands also change the state, so record every command that got a sequence number, with the tick it was read on. Checkpoints fall where `World.Tick % 30 == 0` after a step.

**Done when:**
1. A replay holds the rules version, seed, starting state, every command the server read, refused ones too, and a checksum every 30 ticks. → `ReplayTests.Contains_what_section_23_asks`
2. Playing it back gives the same checksums. → `ReplayTests.Plays_back_identically`
3. With one command changed, it reports the first bad checkpoint, then the exact tick and the field that differs. → `ReplayTests.Finds_the_first_difference`
4. A replay from other rules is reported as incompatible, not as a failure. → `ReplayTests.Other_rules_are_incompatible`
5. `relay-tools replay-verify <file>` exits 0 on a match, 1 on a difference, 2 on incompatible or unreadable. → `ReplayVerifyCommandTests.Exit_codes`

**Must-hold:** 2
