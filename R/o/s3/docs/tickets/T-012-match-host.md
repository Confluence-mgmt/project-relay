## T-012 A real server and two test clients

**User:** Two separate programs play each other through a server.

**Lane:** serial

**Machine:** cloud

**Spec:** 21 (15 snapshots and 30 inputs per second, server decides), 23, 24 (duel conditions), 20 (server and duel commands)

**Owns:** `Server/Relay.Server/**`, `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Server.Tests/**`, `Tests/Relay.Client.Tests/**`, `Tools/Relay.Tools/Duel/**`, `Tests/Relay.Tools.Tests/Duel/**`, `scripts/server.sh`, `scripts/duel.sh`

**Stays out of:** Sim and Protocol

**Blocked by:** T-008, T-009, T-010, T-011

**Good to know:** drive the match through `ReplayRecorder.Step`, made before the first tick, and save with `File.WriteAllBytes`. `RulesHash` in the join message is the `StateHasher` checksum of the bytes of `RulesVersion.Current`. call `Step` exactly once per tick, even with no input. send `CommandHistory` packets again unchanged at 30 per second, or a lost last command stays lost. Clamp aims to the wire limits before sending. The host compares build, rules hash and match id itself, because the codec does not. The join token carries the wanted seat in Phase 1. a client that rejoins continues from the seat's `LastSequence`. The host must refuse a huge jump in sequence number, or a client can lock its own seat for the match. the host takes `IChannel`s from outside, so Steam can replace the test network later. 140 ms round trip is a 70 ms one-way delay. Both ends must be polled until `Open` before anything is sent. To end cleanly: `Close()`, poll until `Closed`, then `Dispose()`.

**Done when:**
1. The server ticks 30 times a second, gives each joined client one seat, and refuses a second client on the same seat, a seventh player and a wrong version. → `MatchHostTests.Seats_and_refusals`
2. The client part keeps the newest snapshot, ignores older ones, and never changes HP by itself. → `ClientStateTests.Only_the_server_changes_hp`
3. Two clients over the in-memory network at 140 ms and 2% loss finish with the same HP as the server, and no hit counts twice. → `DuelTests.Everyone_agrees_on_hp`
4. `scripts/duel.sh` starts one server and two client processes on this machine. They walk, one attacks, all three print the same final HP, a replay file is saved, and it verifies. → `DuelCommandTests.Three_processes_agree`
5. `scripts/server.sh` runs a debug server that waits for clients. The release build says it has no network yet and exits with an error. → `MatchHostTests.Release_has_no_open_door`

**Must-hold:** 2, 3, 5
