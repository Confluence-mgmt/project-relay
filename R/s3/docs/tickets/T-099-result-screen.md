## T-099 The end of a match

**User:** When the core falls I see who won and what everybody did, and I can play again.

**Lane:** serial

**Machine:** cloud

**Spec:** 07, 16, 19, 25, RULINGS R94

**Owns:** `Game/Assets/Relay/**`, `Tests/Unity/**`

**Stays out of:** Rules, server, protocol. What the client does not know yet is listed, not invented

**Blocked by:** T-088, T-091

**Good to know:** look at how League and Dota lay out Tab and the end screen, then make ours: same idea, own look. Tab shows six heroes with takedowns, deaths, assists, last hits and, later, items and levels: leave their place. Nothing about the enemy that `docs/VISIBILITY` rules or R92 to R94 hide.

**Done when:**
1. Victory or defeat, how it ended, length, and one row for each of the six. → `ResultScreenTests.Six_rows`
2. Hold Tab for the same table during the match, without a new object on a frame. → `ResultScreenTests.Tab_makes_nothing_new`
3. Enter plays again, closing never leaves a program behind. → `ResultScreenTests.Again`

**Must-hold:** 2
