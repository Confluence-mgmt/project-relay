## T-095 Stats, items and trees, as a design

**User:** I earn gold, buy an item, and feel my hero get stronger in the way I chose.

**Lane:** parallel

**Machine:** cloud

**Spec:** 05, 08, 11 to 15, 37, 38, `docs/VISION.md` points 2 and 5, R105, R106

**Owns:** `docs/design/STATS.md`, `docs/design/ITEMS.md`, `docs/design/TREES.md`

**Stays out of:** Code

**Blocked by:** T-061

**Done when:**
1. STATS.md takes League's stat system over for our match: every stat kept or left out with a reason, formulas in whole numbers, base and growth for six heroes, levels and where they come from.
2. ITEMS.md has the shop, prices against measured income, 18 to 24 own items with stats and passives, recommended builds, and counters.
3. TREES.md is rewritten in stats, two trees for each hero, Kite's head-hunt worked out in full.
4. `python3 scripts/lint_project.py` and the tests pass. Each document starts with a page Michael reads in two minutes. Trees and builds are played against each other in our simulation where the heroes exist.
5. The tickets that build it are listed at the end of ITEMS.md.

**Must-hold:** none
