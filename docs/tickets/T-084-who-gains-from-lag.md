## T-084 Who gains from lag, checked by itself

**User:** No hero and no trick ever turns a bad line into an advantage.

**Lane:** parallel

**Machine:** cloud

**Spec:** 21, 25, `docs/design/PING.md`, RULINGS R90

**Owns:** `Tools/Relay.Tools/Ping/**`, `Tests/Relay.Tools.Tests/Ping/**`

**Stays out of:** Sim, server, client code

**Blocked by:** T-077, T-065

**Good to know:** starts from the measuring program on `claude/run-T-077-1`, folder `Tools/PingProbe`. Two cases favoured the longer line with bots that act on the first possible tick (57 to 43 for 50 ms against 20 ms). Explained: not lag, but one tick later than an identical robot on the same beat. The fairness tests use the uneven bot, limit 52 of 100, and errors count even when they glide.

**Done when:**
1. `relay-tools ping` plays unequal lines and lag switches for every pair of heroes and prints who gains. → `PingTests.Nobody_gains`
2. Snaps and corrections stay within the limits per ping band of PING.md. → `PingTests.Within_the_bands`
3. The unexplained case is explained, and fixed or turned into a ticket. → `docs/design/PING.md`

**Must-hold:** 1
