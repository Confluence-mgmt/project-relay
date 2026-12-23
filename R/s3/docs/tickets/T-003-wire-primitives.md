## T-003 Safe reading and writing of network bytes

**User:** A broken or hostile packet cannot crash a match.

**Lane:** parallel

**Machine:** cloud

**Spec:** 39 (wire defaults: little-endian, bounded lengths, reject before changing state)

**Owns:** `Game/Packages/com.relay.protocol/Runtime/Protocol/Wire/**`, `Tests/Relay.Protocol.Tests/Wire/**`

**Stays out of:** The message types (T-008)

**Blocked by:** none

**Done when:**
1. `WireWriter` and `WireReader` handle u8, u16, u32, u64, i32, bool and length-limited byte blocks, little-endian. Byte layouts are written in the test. → `WireTests.Known_bytes`
2. Reading past the end, a length over its limit, or a bool that is not 0 or 1 sets a failed state and never throws or allocates by the claimed length. → `WireTests.Bad_input_fails_quietly`
3. The writer refuses to go over the buffer it was given. → `WireTests.Writer_is_bounded`
4. 100,000 random byte strings from a fixed seed never throw. → `WireTests.Random_bytes_never_throw`

**Must-hold:** none
