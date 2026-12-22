## T-008 Network messages, version 1

**User:** The game and the server speak the same language, and refuse a wrong version.

**Lane:** parallel

**Machine:** cloud

**Spec:** 21 (minimum wire contract), 39 (wire defaults, 1,100-byte datagrams)

**Owns:** `Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/**`, `Tests/Relay.Protocol.Tests/Messages/**`

**Stays out of:** Wire primitives (T-003), channels (T-009)

**Blocked by:** T-003, T-004

**Good to know:** `SimEvent` cannot be built outside Sim, so CombatEvent is its own message type. Read every field, then check `IsComplete` once. The wire types are passed by `ref`.

**Done when:**
1. Join, Command, Snapshot, CombatEvent and Finish go out and come back unchanged. → `MessageTests.Round_trip`
2. A wrong version, an unknown type or enum, or an impossible length is refused with a reason. → `MessageTests.Refusals_name_a_reason`
3. A command packet carries the newest command and the two before it. → `MessageTests.Commands_repeat_the_last_two`
4. A full snapshot of six heroes fits in 1,100 bytes. → `MessageTests.Six_heroes_fit_one_packet`
5. No message sent by a client has a field for damage, a hit or a result, and the seat is not in it either: the server knows the seat. → `MessageTests.Clients_send_intent_only`
6. 100,000 random packets from a fixed seed never throw. → `MessageTests.Random_packets_never_throw`

**Must-hold:** 3
