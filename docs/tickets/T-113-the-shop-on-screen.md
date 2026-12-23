## T-113 The shop on screen

**User:** I press P, understand in five seconds what to buy, and V buys the next good thing without looking.

**Lane:** parallel

**Machine:** cloud

**Spec:** 16, 19, 25, `docs/design/ITEMS.md`, `docs/design/STATS.md`

**Owns:** `Game/Assets/Relay/Runtime/Shop/**`, `Tests/Unity/Relay.Game.CloudTests/Shop/**`

**Stays out of:** `Runtime/Interface/**` and `Runtime/Duel/**` (T-111) beyond using them, rules, protocol

**Blocked by:** T-099

**Good to know:** the window only shows what an interface tells it (my gold, items, stats, where I am, what the build says next, why not), so it works on made-up numbers now and on the real match later. The items come from the table of T-109. Learn from League's, Dota's and Wild Rift's shops, what new players curse there, then make ours in the look of T-099. No icons from other games: simple signs of our own by stat colour until there are real ones.

**Done when:**
1. All items by role and by stat, search, the parts of an item and what it builds into, my stats before and after, the recommended build with its next step marked. → `ShopWindowTests.Shows`
2. Buy, sell, take back by click, right click and key, and why something is refused. → `ShopWindowTests.Asks`
3. Open anywhere to look, buying only where the rules allow it, never covering the way home: closes when I walk away or am hurt. → `ShopWindowTests.Never_in_the_way`
4. Three window sizes, no new object on a frame while closed. → `ShopWindowTests.Sizes`
5. Pictures at 1920x1080 for the orchestrator before the polish.

**Must-hold:** none
