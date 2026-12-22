## T-037 Abilities in a real match

**User:** Two programs join one server, and both Jinwoos use every button over the network.

**Lane:** serial

**Machine:** cloud

**Spec:** 12, 21, 22

**Owns:** `Server/Relay.Server/**`, `Tests/Relay.Server.Tests/**`, `Tools/Relay.Tools/**`, `Tests/Relay.Tools.Tests/**`

**Stays out of:** Simulation, wire format, event filtering (T-029)

**Blocked by:** T-027, T-036

**Good to know:** the replay page keeps only `Damage` and `Miss` events today, so an execute (`Executed`) and a block do not show. `RefusalTests.cs` still says "Nobody can cast before T-027". Orders given before the match starts are thrown away except the newest three. After a crash the failing commands are only in memory (`ReplayRecorder.Fault`, T-034): once that is merged, have the server write them to its log. `MatchSettings` still defaults to `HeroDef.Jinwoo`, which has no abilities. The real one is `JinwooKit.Hero`, with R from 01:30. `JinwooKit.Practice` has R from the start. An event that the message format rejects voids the match, so play long matches with every kind of event through the real host.

**Done when:**
1. A match uses Jinwoo's real kit by default, and a setting switches to the practice kit. → `MatchHostTests.Matches_use_the_real_kit`
2. The duel programs use Q, W, E and R, and both players and the server agree on HP, casts, blocks and the result. → `DuelTests.A_duel_with_every_button`
3. 20 random matches with all buttons run through the real host without a void match, and every replay verifies. → `DuelTests.Random_duels_never_void`
4. The same duel at 80 ms delay and 2% loss still ends with the same result on both sides. → `DuelTests.A_duel_on_a_bad_connection`
5. The replay page shows casts, blocks, shields and the dragon well enough to follow the fight, and long damage numbers are no longer cut off at the right edge. → `ReplayPageTests.Shows_abilities`

**Must-hold:** 2, 3
