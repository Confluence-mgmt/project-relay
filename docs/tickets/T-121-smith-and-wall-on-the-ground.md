## T-121 The Smith and the wall on the ground

**User:** I see Braum's wall come up, and I see what the Smith is about to do.

**Lane:** serial

**Machine:** cloud

**Spec:** 04, 10, 16, RULINGS R27, R84, R115, R122

**Owns:** `Game/Assets/Relay/Runtime/Smith/**`, `Game/Assets/Relay/Runtime/Ramparts/**`, `Game/Assets/Relay/Runtime/Match/MatchText.cs`, `Tests/Relay.Game.CloudTests/Smith/**`

**Stays out of:** rules, server, protocol

**Blocked by:** T-086, T-111, T-119

**Good to know:** without this players hit an invisible wall from 1:30 on.

**Done when:**
1. Seam for 17 ticks, then the wall, both from the snapshot. → `RampartViewTests.Seam_then_wall`
2. The Smith's line, seals, kneeling, claim ring, return and rams. → `SmithViewTests.Shows_what_he_does`
3. F and the lane ping go out, and letting go always does. → `SmithViewTests.F_and_letting_go`
4. The news name who took a hero down. → `MatchTextTests.Names_the_taker`

**Must-hold:** 1, 2
