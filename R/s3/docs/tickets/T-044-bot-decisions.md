## T-044 What a test bot decides

**User:** Bots last-hit, back off when hurt, clear camps and contest the boss, so a whole match can be played without people.

**Lane:** parallel

**Machine:** cloud

**Spec:** 09, 32 (bots)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Bots/**`, `Tests/Relay.Sim.Tests/Bots/**`

**Stays out of:** World, Loop, Server, Tools (the duel bots stay as they are). Nothing calls these rules yet

**Blocked by:** none

**Good to know:** follow the shape of `Sim/Match` and `Sim/Smith`: plain values in, a wish out ("attack this unit", "walk to this point", "claim"). No `WorldState`. What a bot is given is only what its team may see, so the input type must have no place for a hidden enemy. Section 32 does not define "safe" or "threatened lane": choose simple whole-number rules and name them in the report as proposed rulings.

**Done when:**
1. A bot thinks every 6 ticks, in seat order, and keeps its wish in between. → `BotTests.Thinks_every_six_ticks`
2. The training target stands still and casts the recorded attack on command. → `BotTests.Training_target`
3. A lane bot last-hits when safe, retreats below 30% HP, and otherwise goes with its wave. → `BotTests.Lane_bot`
4. A jungle bot clears camps 1, 2 and 3 in order, helps the nearest threatened lane, then contests a live boss. → `BotTests.Jungle_bot`
5. Its state can be copied and added to the checksum, the same input gives the same wish, and mirrored input gives the mirrored wish. → `BotTests.Mirror_and_state`

**Must-hold:** 2
