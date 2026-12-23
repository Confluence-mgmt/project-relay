## T-102 Stats and levels, as plain rules

**User:** Armor, magic resist, haste, attack speed and levels do exactly what a League player expects.

**Lane:** parallel

**Machine:** cloud

**Spec:** 05, 08, 11, `docs/design/STATS.md` (branch `claude/T-095-stats-items-trees`), RULINGS R105, R106

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Stats/**`, `Tests/Relay.Sim.Tests/Stats/**`

**Stays out of:** Combat, casting, heroes, economy, protocol. Nothing is connected yet: that is its own ticket after T-092

**Blocked by:** none

**Good to know:** as with the Smith (T-038) and the match clock (T-035), the rules come first in new files, without touching the running match. T-095 may still move numbers, so numbers are data in one table and the formulas do not know them. Whole numbers only, every rounding named and tested, no order of items or stacks may change a result.

**Done when:**
1. A sheet built from base, level, items, stacks and specs gives every stat, the same whatever the order. → `StatSheetTests.Order_does_not_matter`
2. Damage, haste, attack speed with hundredths of a tick, crit meter, lifesteal, penetration, healing cut: each formula against worked examples from STATS.md and against League's own published examples. → `StatFormulaTests`
3. XP: who is near a dying minion, camps, takedowns, sharing, catching up, level times as STATS.md says. → `ExperienceTests`
4. Extreme values never overflow, never give 0 or less damage, never heal by hitting. → `StatFormulaTests.Extremes`
5. A list for the connecting ticket: every place in the running match that must change, with file and line. → `docs/UNITS.md` stays, `docs/design/STATS.md` is not touched: the list goes into the pull request

**Must-hold:** none
