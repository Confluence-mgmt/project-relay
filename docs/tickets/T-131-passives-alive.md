## T-131 Passives of items alive

**User:** Finishing an item is a jump I can feel.

**Lane:** serial

**Machine:** cloud

**Spec:** 08, `docs/design/ITEMS.md`, RULINGS R123, R124

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/**`, `Game/Packages/com.relay.protocol/**`, `Game/Packages/com.relay.client/**` and the tests beside them

**Stays out of:** Unity

**Blocked by:** T-123, T-130

**Done when:**
1. Every passive works in a whole match and never twice on one hit. → `PassivesAliveTests`
2. Bots buy and use them, balance measured again. → `docs/design/ITEMS.md`

**Must-hold:** 1
