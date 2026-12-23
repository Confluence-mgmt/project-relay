## T-117 Choosing a spec on screen

**User:** At two minutes I see my hero's two ways, what I get and what I pay, and choose with one key without losing the fight.

**Lane:** parallel

**Machine:** cloud

**Spec:** 08, 16, 19, `docs/design/TREES.md`, RULINGS R29, R106

**Owns:** `Game/Assets/Relay/Runtime/Specs/**`, `Tests/Unity/Relay.Game.CloudTests/Specs/**`

**Stays out of:** `Runtime/Interface/**`, `Runtime/Duel/**`, `Runtime/Shop/**` beyond using them, rules, protocol

**Blocked by:** T-099

**Good to know:** like the shop (T-113) it shows what an interface tells it. A choice comes at 02:00 and 06:00, also while dead, secret until 15 s later. Nobody reads a page in a fight: two cards, a picture of the idea, three lines each.

**Done when:**
1. Both specs, then both upgrades, by key and click, the time left, what happens without a choice. → `SpecWindowTests.Choose`
2. Never over the hero and the 6 m around him, small when he fights, nothing pressed by accident. → `SpecWindowTests.Never_in_the_way`
3. After the choice: what each side chose, on the hero row and in Tab, once the rules make it known. → `SpecWindowTests.Known_to_all`
4. Pictures at 1920x1080 for the orchestrator before the polish.

**Must-hold:** none
