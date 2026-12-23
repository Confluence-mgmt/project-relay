## T-030 Your own hero answers at once

**User:** Movement feels immediate, even at 140 ms.

**Lane:** serial

**Machine:** cloud

**Spec:** 04 (acknowledge in one frame), 21 (timing policy), 27 (week 6)

**Owns:** `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Client.Tests/**`, `Tools/Relay.Tools/Duel/**`, `Tests/Relay.Tools.Tests/Duel/**`

**Stays out of:** Sim, Server, Protocol

**Blocked by:** T-029

**Good to know:** orders a player gives before the match starts are thrown away except the newest three (T-036, T-037). The duel bot waits for tick 1. A real client should too, or say it.

**Done when:**
1. Your own movement and windup start on the next client tick, then follow the server. → `PredictionTests.Starts_at_once`
2. After a correction, unacknowledged orders are replayed. Errors under 0.5 m are smoothed over 100 ms, larger ones snap and are counted. → `PredictionTests.Corrects_smoothly`
3. HP, cooldown results, blocks and kills are never predicted as facts. → `PredictionTests.Never_invents_an_outcome`
4. `relay-tools duel` runs bot duels at 30, 80 and 140 ms with 2% loss and prints correction sizes and guard success for each. → `DuelReportTests.Three_delays`

**Must-hold:** 3
