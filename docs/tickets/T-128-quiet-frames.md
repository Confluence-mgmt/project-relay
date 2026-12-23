## T-128 A quiet frame stays quiet

**User:** none, this is for us: the check never goes red by chance, and the game does not stutter.

**Lane:** parallel

**Machine:** cloud

**Spec:** 19, 21

**Owns:** `Tests/Relay.Game.CloudTests/ScreenLookTests.cs`, `Tests/Unity/StandIns/**`

**Stays out of:** the limit of 64 bytes

**Blocked by:** T-111

**Good to know:** `A_full_screen_makes_nothing_new` said 79 bytes with two effects on #96 and #104, and passed on main.

**Done when:**
1. The cause is named and gone at its source, 20 runs with every core busy. → `ScreenLookTests.A_full_screen_makes_nothing_new`

**Must-hold:** 1
