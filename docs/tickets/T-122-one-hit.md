## T-122 Two item passives on one hit

**User:** No pair of items kills a healthy hero with one button.

**Lane:** parallel

**Machine:** cloud

**Spec:** 08, `docs/design/ITEMS.md`, `docs/design/TREES.md`

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Specs/PassiveRules.cs`, `Tests/Relay.Sim.Tests/Specs/**`, `docs/design/ITEMS.md`, `docs/design/TREES.md`

**Stays out of:** the match itself

**Blocked by:** T-095, T-118

**Done when:**
1. One hit uses up both, only the larger pays, the block bonus does not multiply it. → `OneButtonTests`

**Must-hold:** 1
