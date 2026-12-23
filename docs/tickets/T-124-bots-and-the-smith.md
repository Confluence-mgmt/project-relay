## T-124 Bots know the Smith

**User:** Bots fight for the Smith, so he matters when I play against them.

**Lane:** parallel

**Machine:** cloud

**Spec:** 10, 18, RULINGS R27, R110, R122

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Bots/**`, `Tests/Relay.Sim.Tests/Bots/**`, `docs/design/BOTS.md`

**Stays out of:** rules, server, client

**Blocked by:** T-097, T-119, T-123

**Done when:**
1. Each level goes there, blocks, claims and disturbs in its own way. → `BotSmithTests`
2. No bot uses what a person cannot see. → `BotSmithTests.Knows_only_what_he_sees`
3. Claims a match, length and wins on fresh seeds. → `docs/design/BOTS.md`

**Must-hold:** 2
