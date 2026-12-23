## T-085 Short corrections glide

**User:** On a normal line my hero hardly ever hops. A dash that began a step late on the server slides into place.

**Lane:** serial

**Machine:** cloud

**Spec:** 21, `docs/design/PING.md`, RULINGS R90

**Owns:** `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Client.Tests/**`

**Stays out of:** Sim, server, protocol

**Blocked by:** T-077, T-080, T-091

**Good to know:** at 80 to 140 ms, 85 to 95% of the snaps are under 1.3 m, and one tick of Phantom Step is 643 mm while we snap from 500 mm. Changes the 0.5 m of SPEC 21. Only the picture glides: aim, range and orders use the true place at once.

**Done when:**
1. Errors up to 1.3 m glide within the time PING.md gives, larger ones snap. The SUM of what is still left and what is new never exceeds 1.3 m. → `PredictionTests.Never_drawn_further_off_than`
   Every error of 0.5 m or more is still counted against the old limits (1.5 and 4.5 a minute), glide or not. → `PredictionTests.Glides_up_to`
2. What the player aims at and from is the true place, never the gliding one. → `PredictionTests.Aims_from_the_truth`
3. A short film at 80 and 140 ms, before and after, for Michael.

**Must-hold:** 2
