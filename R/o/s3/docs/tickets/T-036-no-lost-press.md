## T-036 One lost packet never eats a button press

**User:** Press four things very fast on a bad connection, and each of them still arrives or tells you why not.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04 (input), 21 (network protocol), 22 (match end)

**Owns:** `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Client.Tests/**`, `Tests/Relay.Protocol.Tests/Messages/**`, `Server/Relay.Server/MatchHost.cs`, `Tests/Relay.Server.Tests/**`, `Tools/Relay.Tools/Duel/**`, `Tests/Relay.Tools.Tests/Duel/**`

**Stays out of:** Simulation, wire format, event filtering (T-029)

**Blocked by:** T-032

**Good to know:** found in the review of T-032. A packet carries the newest three orders and may now hold three new ones, so an older one can leave after a single send. `LastSequence` is only the highest number read, not proof that every order before it was read.

**Done when:**
1. Every order goes out in at least two packets, however fast the input, and none is lost or doubled when any single packet is lost. → `MatchClientTests.One_lost_packet_loses_no_order`
2. An order that must wait for the next packet is delayed by one send at most, and the limit on waiting orders still holds. → `MatchClientTests.Waiting_orders_are_bounded`
3. The comments on `LastSequence` say what it really means.
4. No code compares the build number with a written number. → `MessageTests.One_definition_of_the_version`
5. A player who joined but never gave an order can still lose: the match ends when he dies, and seats nobody ever took stay plain targets. → `MatchHostTests.A_silent_player_can_lose`
6. The duel program prints why a join was refused, and one test runs a refused join and a refused order through the real client and server together. → `DuelTests.A_refusal_reaches_the_player`

**Must-hold:** 3
