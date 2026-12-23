## T-091 The match says who is who

**User:** I see at once that the red jungler is Braum, and my window draws and predicts him as Braum.

**Lane:** serial

**Machine:** cloud

**Spec:** 04, 20, 21, 37, RULINGS R35, R49, R92

**Owns:** `Game/Packages/com.relay.protocol/**`, `Server/Relay.Server/**`, `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Protocol.Tests/**`, `Tests/Relay.Server.Tests/**`, `Tests/Relay.Client.Tests/**`

**Stays out of:** Sim, match rules

**Blocked by:** T-073, T-081

**Good to know:** found by T-081: no message says who a hero is, so a client draws and predicts all six as Jinwoo unless it is started with the same line-up. The line-up is public (everyone sees the picks). Seats with bots are marked in the scoreboard, as League marks them. The window must also show another hero's own reach, abilities, cooldown icons and a stand-in that looks different.

**Done when:**
1. The join answer names hero, team, seat, player name and whether a bot plays it. A change of player is announced. → `LineUpTests.Everybody_knows_who_is_who`
2. The client predicts with the right kit for each seat, also after a rejoin. → `LineUpTests.Predicts_the_right_hero`
3. The window draws three different stand-ins, names, and the own hero's buttons for Jinwoo, Braum and Kite. → `MatchScreenTests.Three_heroes`
4. A strange or missing hero number refuses the join with a clear line. → `LineUpTests.Unknown_hero`

**Must-hold:** none
