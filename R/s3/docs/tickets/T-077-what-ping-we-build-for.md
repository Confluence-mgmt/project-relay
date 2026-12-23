## T-077 What ping we build for

**User:** On a normal connection it feels instant, and nobody wins by lagging.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04, 21, 25, RULINGS R90

**Owns:** `docs/design/PING.md`

**Stays out of:** Code

**Blocked by:** T-030

**Good to know:** Michael asked for real research: what do the leading studios optimise for, and how do they stop ping abuse without building the game around high ping? He expects 10 to 80 ms for most players.

**Done when:**
1. What Riot, Valve, Blizzard and others say themselves about target ping, prediction, lag compensation, buffering and abuse, with sources, and what real players' ping looks like. → `docs/design/PING.md`
2. Our own duel measured at 10, 30, 50, 80, 100, 140 and 200 ms, with jitter and loss, both sides at different pings: who gains? → the same file
3. Limits for snaps and corrections per ping band, server regions, what happens above the band, and which tests change. The first half page is for Michael.

**Must-hold:** none
