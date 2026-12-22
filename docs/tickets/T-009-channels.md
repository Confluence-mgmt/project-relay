## T-009 Test network with delay and loss

**User:** Bad internet can be tried on one machine.

**Lane:** parallel

**Machine:** cloud

**Spec:** 21 (reliable and unreliable lanes), 34 (local channel with delay and loss, left out of Playtest builds)

**Owns:** `Game/Packages/com.relay.protocol/Runtime/Protocol/Channels/**`, `Game/Packages/com.relay.devnet/Runtime/DevNet/**`, `Tests/Relay.Protocol.Tests/Channels/**`

**Stays out of:** Steam networking (Phase 2)

**Blocked by:** none

**Done when:**
1. `IChannel` offers reliable ordered and unreliable sequenced sends, receive, and a clear closed state. It lives in Protocol. The two channels below live in DevNet. → `ChannelTests.Contract` (runs against both)
2. The in-memory channel takes delay, jitter, loss, reorder and a seed. The same seed gives the same delivery. Time is passed in, never read from a clock. → `MemoryChannelTests.Same_seed_same_delivery`
3. With 2% loss and 140 ms round trip, reliable messages all arrive in order. → `MemoryChannelTests.Reliable_survives_loss`
4. The UDP channel listens on 127.0.0.1 only and refuses any other address. → `UdpDevChannelTests.Loopback_only`
5. A release server still has no DevNet in it. → step 4 of `scripts/check.sh`

**Must-hold:** 5
