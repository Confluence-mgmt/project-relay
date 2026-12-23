## T-116 The dash starts on time

**User:** I press E and my hero is where I see him, also on a normal line.

**Lane:** serial

**Machine:** cloud

**Spec:** 21, `docs/design/PING.md`, RULINGS R90, R95, R113, R121

**Owns:** `Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs`, `Game/Packages/com.relay.client/Runtime/Client/OwnActions.cs`, `Tests/Relay.Client.Tests/Prediction/**`

**Stays out of:** Rules, server, Unity

**Blocked by:** T-103

**Good to know:** found by T-103: E pressed in a windup is corrected by exactly one step (643 mm), R by up to 222 mm, at 30, 80 and 140 ms and out of standing too. It looks like a client that starts one tick late. T-085 lets it glide, so nobody jumps, but a dash that begins right is better than one that glides.

**Done when:**
1. Why, shown by a trace of one press on client and server, tick by tick. → the pull request
2. E and R out of standing, walking and a windup start on the server's tick in at least 9 of 10 presses on a steady line. → `PredictionTests.A_dash_starts_on_time`
3. The table of PING.md again, before and after. → `docs/design/PING.md`

**Must-hold:** 2
