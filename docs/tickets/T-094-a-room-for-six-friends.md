## T-094 A room for six friends, as rules

**User:** I open a room, my friends come in with a code, we pick sides and heroes, everyone presses ready, and after the match we play again.

**Lane:** parallel

**Machine:** cloud

**Spec:** 22, 39 (Room rules, the table of operations), 03, 15 (Choice rules), RULINGS R100

**Owns:** `Server/Relay.Rooms/**`, `Tests/Relay.Rooms.Tests/**`, `docs/design/ROOMS.md`

**Stays out of:** Accounts, Steam, HTTP, the match server, Unity. No real player data

**Blocked by:** none

**Good to know:** pure rules with a clock that is passed in, like the match itself. Everything that arrives carries a request ID and the revision it expects, so a doubled or late press never does something twice. Bots can fill empty seats (T-081), so a room may start with one to six people. How League, Dota and small party games do lobby, hero pick and rematch: borrow what players know. Pick without bans: six heroes, one of each per team, mirrors allowed. Enemy picks are shown only after everyone has locked.

**Done when:**
1. Code, join, seats, swap with both agreeing, leader, leave, expiry. → `RoomTests.From_code_to_full`
2. Ready check of 20 s, hero pick with locks and time-outs, side names, then load, results, rematch with everything reset. → `RoomTests.Two_matches_in_a_row`
3. 100,000 random actions with doubled, late and foreign requests: no seat twice, no player in two seats, nothing stuck, nothing betrayed of the enemy's picks. → `RoomTests.Nothing_breaks_it`
4. Two pages: every screen and button a player needs, in words, for the window later. → `docs/design/ROOMS.md`

**Must-hold:** none
