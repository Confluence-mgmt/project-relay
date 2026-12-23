## T-111 One look for the whole screen

**User:** Everything on my screen belongs to one game, and in a fight I see at a glance what matters.

**Lane:** serial

**Machine:** cloud

**Spec:** 16, 19, 24, 25, `docs/design/STATS.md`, `docs/design/ITEMS.md`, RULINGS R85, R92 to R94, R115

**Owns:** `Game/Assets/Relay/Runtime/Interface/**`, `Game/Assets/Relay/Runtime/Duel/**`, `Tests/Unity/Relay.Game.CloudTests/Interface/**`

**Stays out of:** `Game/Assets/Relay/Runtime/Heroes/**`, rules, protocol, server

**Blocked by:** T-099

**Good to know:** T-099 set letters, colours and panels in one place. The rest still has Unity's own letters and black boxes. Look first at how League, Dota, Heroes of the Storm and Wild Rift lay out a fight, what the eye needs in half a second, then make ours. Leave places for level, experience, items, stats and the shop: they come next. Readable at 1280x720 and on a wide screen.

**Done when:**
1. Gold, clock (once), gates, camp timers, ability bar with key, cooldown, charges and "cannot now", health, small map frame, news, start and loading texts in the one look. → `ScreenLookTests`
2. The line about corrections only while testing. → `ScreenLookTests.Nothing_for_builders`
3. Nothing on the screen covers the hero or the 6 m around him, at three window sizes. → `ScreenLookTests.The_middle_is_free`
4. No new object on a frame. → the memory tests
5. Pictures at 1920x1080 for the orchestrator before the polish.

**Must-hold:** 2
