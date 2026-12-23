## T-081 Bots fill the empty seats

**User:** I start a match alone and five bots play with and against me.

**Lane:** serial

**Machine:** cloud

**Spec:** 07, 21, 24, RULINGS R22 to R28

**Owns:** `Server/Relay.Server/**`, `Tests/Relay.Server.Tests/BotSeatTests.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Bots/**`

**Stays out of:** Unity, rules

**Blocked by:** T-059, T-066, T-080

**Good to know:** the simplest way, found in T-066: before each step the server calls `MatchBots.Think(world)` and adds their orders to the queue. About 0.03 ms a tick for six. The replay records their orders like any others. The bots must learn to recall.

**Done when:**
1. `--map full --bots regular` starts a match with one player and five bots to a winner. → `BotSeatTests.One_player_five_bots`
2. Bots in the server know no more than a player on their team. → `BotSeatTests.They_do_not_cheat`
3. A player who leaves is replaced by a bot, and gets his seat back. → `BotSeatTests.Comes_back`

**Must-hold:** 2
