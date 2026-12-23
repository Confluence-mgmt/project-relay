## T-017 Close a gap in the local test network

**User:** The unprotected test network can never be pointed at another machine, even by mistake.

**Lane:** parallel

**Machine:** cloud

**Spec:** 34 (no unauthenticated fallback on internet builds)

**Owns:** `Game/Packages/com.relay.devnet/Runtime/DevNet/UdpDevChannel.cs`, `Tests/Relay.Protocol.Tests/Channels/UdpDevChannelTests.cs`

**Stays out of:** Everything else

**Blocked by:** T-009

**Done when:**
1. `UdpDevChannel.Connect` keeps its own copy of the address, so changing the caller's object afterwards has no effect. → `UdpDevChannelTests.Loopback_only`
2. A new connection from a port that was used before opens cleanly and closes the old one. → `UdpDevChannelTests.Same_port_new_connection`

**Must-hold:** 5
