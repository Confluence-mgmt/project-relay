## T-043 Skill choices as plain rules

**User:** At 02:00 and 06:00 a player picks one of two paths, once, and never loses the pick.

**Lane:** parallel

**Machine:** cloud

**Spec:** 08 (last paragraph), 13 (tree), 15 (choice rules), 32, 38 (final interaction defaults)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Choices/**`, `Tests/Relay.Sim.Tests/Choices/**`

**Stays out of:** World, Casting, Heroes, Loop, what each branch changes. Nothing calls these rules yet

**Blocked by:** none

**Good to know:** follow the shape of `Sim/Match` and `Sim/Smith`: a small state of its own plus functions that take plain values and give back the next state and what happened. No `WorldState`. An upgrade belongs to the branch that was picked.

**Done when:**
1. The branch opens at 02:00 and the upgrade at 06:00, each for 15 s, also for a dead hero. → `ChoiceTests.Opens_on_time`
2. The first valid pick before the deadline is final. Late, repeated and invalid ones change nothing and say why. → `ChoiceTests.First_pick_is_final`
3. Without a pick, the left option is taken exactly at the deadline. → `ChoiceTests.Left_at_the_deadline`
4. A pick takes effect only once the current cast and its recovery are over, before the next new cast. → `ChoiceTests.Waits_for_the_cast`
5. A running cooldown keeps its fraction, rounded up, and charges keep their number. → `ChoiceTests.Cooldowns_keep_their_fraction`
6. The state is kept per seat and tier, can be copied and added to the checksum, and six players never affect each other. → `ChoiceTests.State`

**Must-hold:** 2
