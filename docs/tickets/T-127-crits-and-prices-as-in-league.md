## T-127 Crits and prices as in League

**User:** My crits are a thrill, and my items come when I expect them from League.

**Lane:** serial

**Machine:** cloud

**Spec:** 08, `docs/design/STATS.md`, `docs/design/ITEMS.md`, `docs/design/TREES.md`, RULINGS R123, R124

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Stats/**`, `Game/Packages/com.relay.core/Runtime/Sim/Items/**`, `Game/Packages/com.relay.core/Runtime/Sim/Specs/**`, `docs/design/STATS.md`, `docs/design/ITEMS.md`, `docs/design/TREES.md` and the tests beside them

**Stays out of:** Unity, server, protocol

**Blocked by:** T-095, T-109, T-118, T-122, T-110

**Done when:**
1. Crits by chance from the match's seed; the same recording gives the same crits. → `CritTests`
2. Prices, combine costs and gold from League with one factor for our match, each with its source. → `docs/design/ITEMS.md`
3. First, second and third item at the same share of a match as in League, measured. → `docs/design/ITEMS.md`
4. One button still never kills a healthy hero. → `OneButtonTests`

**Must-hold:** 1, 4
