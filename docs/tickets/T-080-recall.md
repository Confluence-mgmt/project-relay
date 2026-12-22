## T-080 Recall

**User:** I press B, stand still for five seconds, and I am home. Whoever hits me stops it.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04, 05, 07, 18, RULINGS R29, R37, R47, R53

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/**`, `Tests/Relay.Sim.Tests/Recall/**`, `Tests/Relay.Server.Tests/RecallTests.cs`

**Stays out of:** Gold, camps, lanes, Unity

**Blocked by:** T-059, T-065

**Good to know:** the whole-match bots spend 23% of a laner's match walking. Spec: 5 s channel to base, any hit with damage to shield or HP interrupts it, and `tick.Teleport` is made for it. League's recall is the model for everything the spec leaves open: moving, attacking or casting ends it, being stunned ends it, a minion's hit ends it, enemies who see you see it. Small changes outside the folder (command, hero state, intake, protocol, snapshot) are allowed and named in the report.

**Done when:**
1. 150 ticks standing, then at the fountain. Every way to end it has a test. → `RecallTests.Every_way_to_end_it`
2. Seen by enemies who see him and by nobody else, start and end, also in brush. → `RecallTests.Nobody_else_learns_of_it`
3. Clone, checksum and replay carry it, both teams equal. → `RecallTests.Saved_and_fair`

**Must-hold:** 2
