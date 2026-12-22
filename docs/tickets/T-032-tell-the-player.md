## T-032 Tell the player why, and carry abilities

**User:** When the server refuses a join or an order, the player's game knows the reason instead of just losing the connection.

**Lane:** serial

**Machine:** cloud

**Spec:** 21 (minimum wire contract), 24 (failure visible to the player), 32 (rejections)

**Owns:** `Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/**`, `Tests/Relay.Protocol.Tests/Messages/**`, `Server/Relay.Server/**`, `Tests/Relay.Server.Tests/**`, `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Client.Tests/**`

**Stays out of:** Sim, DevNet, Tools

**Blocked by:** T-008, T-012, T-023

**Done when:**
1. A refused join gets a message with a named reason (wrong version, wrong rules, seat taken, match full, match over) before the channel closes, and the client shows that reason in its state. → `RefusalTests.Join_reason_reaches_the_client`
2. An accepted join tells the client its seat. → `RefusalTests.Seat_is_confirmed`
3. A refused order tells only the player who gave it, with its sequence number and reason, and never reveals anything about a hidden enemy. → `RefusalTests.Order_reason_is_private`
4. Build number, rules hash and seat token are defined once, in Protocol, and used by both sides. → `MessageTests.One_definition_of_the_version`
5. A flood of refused orders cannot make the server send without limit. → `RefusalTests.Replies_are_bounded`

6. The four cast verbs and every ability event travel over the network, with the same strict checks as before. → `MessageTests.Round_trip`, `MessageTests.Clients_send_intent_only`

**Must-hold:** 3
