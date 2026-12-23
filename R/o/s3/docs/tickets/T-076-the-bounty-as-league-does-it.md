## T-076 The bounty, as League does it

**User:** When somebody runs away with the match, killing him is worth a lot, and I see it coming, as in League.

**Lane:** serial

**Machine:** cloud

**Spec:** 08, `docs/design/PACE.md` (bounty), RULINGS R22, R41, R54, R78, R88

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Match/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Economy/**`, `Tests/Relay.Sim.Tests/Match/**`

**Stays out of:** Camps, the Smith, protocol, Unity

**Blocked by:** T-061, T-067

**Good to know:** Michael: "the exact same system League or Dota does". No formula of our own. One scale factor for our smaller economy, written down. The state a bounty needs must be in clones, the checksum and the replay.

**Done when:**
1. It builds, is worth less, is switched off, pays and resets as PACE.md says, each rule with its own test. → `BountyTests`
2. Equal for both teams and all seats, also with several deaths on one tick. → `BountyTests.No_side_has_an_edge`

**Must-hold:** 2
