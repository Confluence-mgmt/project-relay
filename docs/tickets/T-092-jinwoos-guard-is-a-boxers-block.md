## T-092 Jinwoo's guard is a boxer's block

**User:** I press W, his arms go up in front of his face, and for two and a half seconds whatever comes from the front is parried. No split-second timing.

**Lane:** serial

**Machine:** cloud

**Spec:** 10, 12, 38, `docs/VISION.md`, RULINGS R42, R66, R72, R83, R84, R96, R101

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Game/Packages/com.relay.core/Runtime/Sim/Bots/**`, `Tests/Relay.Sim.Tests/Heroes/**`, `Tests/Relay.Sim.Tests/Combat/**`, `Tools/Relay.Tools/Matrix/**`, `docs/design/MATRIX.md`

**Stays out of:** Protocol unless the picture needs it, Unity

**Blocked by:** T-081, T-083, T-090

**Good to know:** Michael, 23 December: the old W "makes the player time it, that's not realistic. When he presses W he puts his hands up like a normal boxer block in front of his face, and the parry lasts 2, 3 seconds, probably 2.5, so it's not too OP." Today the window is 6 ticks and stops one hit. New: 75 ticks, front 60 degrees either side, every blockable hit is parried. Hands up means no punching: he walks slower, faces his aim, and any attack or ability ends the block. The bonus of Perfect Counter counts what he absorbed, same cap. Open numbers to settle with bots: walking speed, cooldown (10 s now), whether the cooldown starts when the block ends. How to beat him: walk around him, wait, unblockable hits, stun from behind. Much hangs on the old short window: the break of a camp (R83), the Smith's two blocks (R84), the Forged Guard, bots that time their guard, the client's guard limits (PING.md). Look at each.

**Added after Michael's first whole match, 23 December:**
- "His R feels horrible, the cast time is way too long." Dragon Kick releases on tick 12 instead of 27, control is back on 24, the 2 m leap is on ticks 3 to 11 (R108). It stays a skill shot that can miss. The price is width, then damage, then cooldown, never the release.
- "W goes off where I'm pointing, not where I'm already looking." Body, block and cast face the cursor from the tick of the press until the block ends, whichever way he walks, also out of a basic's windup, and the client shows it at once (R109).

**Done when:**
1. The block as described, with a clear end and a way to end it early. → `JinwooTests.Hands_up`
2. Camps, Smith numbers and bots follow, first round of the jungle measured again. → `HeroRouteTests`, `docs/design/PACE.md`
3. Duels and 3v3 against Braum and Kite, no hero above 60 in 100 in 3v3. Too strong: walking speed first, then cooldown, never back to split-second timing. → the ticket's report
4. A proposal in ten lines, not built, for Braum's and Kite's W by the same idea. → `docs/design/GUARD.md`

5. The new kick: how often regular bots escape it at 8 and 12 m, and how late a walker can still step aside. → `KickAnswerTests`
6. He faces the cursor for the whole block, in the rules and in the prediction. → `JinwooTests.He_faces_the_cursor_and_nothing_turns_him`, `NewCastRulesTests.A_block_faces_the_cursor_at_once`

**Must-hold:** none
