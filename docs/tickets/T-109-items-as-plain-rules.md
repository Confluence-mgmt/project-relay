## T-109 Items and the shop, as plain rules

**User:** I buy, build, sell and take back, and my stats are exactly what the shop said.

**Lane:** parallel

**Machine:** cloud

**Spec:** 08, `docs/design/ITEMS.md` and `STATS.md` (branch `claude/T-095-stats-items-trees`), RULINGS R92, R94, R105

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Items/**`, `Tests/Relay.Sim.Tests/Items/**`

**Stays out of:** `Sim/Stats/**` beyond using it, economy, combat, protocol, bots. Nothing is connected yet

**Blocked by:** T-102

**Good to know:** as T-102: rules in new files, numbers and items as data in one table, because T-095 still measures them. A passive is a small rule that is asked at named moments (a hit lands, I am hit, a block, a takedown, every second, health changes), never code for one hero, and never a list walked in a random order.

**Done when:**
1. Buying, building from parts in any order, slots, boots, selling, undo until you leave the fountain, and why a purchase is refused. → `ShopTests`
2. Gold never comes from nothing, through any order of 100,000 random purchases, sales and undos. → `ShopTests.No_gold_from_nothing`
3. Every item and boot of ITEMS.md as data, its stats in the sheet of T-102. → `ItemTableTests`
4. Every passive as a rule with its limits: stacks, times, cooldowns, once a minute, never on structures or by itself again. Two passives in one moment give the same result in any order. → `PassiveTests`
5. What the shop recommends next for a build. → `ShopTests.Next_in_the_build`
6. A list for the connecting ticket: every moment with file and line. → the pull request

**Must-hold:** none
