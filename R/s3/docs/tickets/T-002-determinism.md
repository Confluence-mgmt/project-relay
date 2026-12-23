## T-002 Random streams and state checksums

**User:** A saved match plays back exactly.

**Lane:** parallel

**Machine:** cloud

**Spec:** 05, 23 (separate random streams, checksum every 30 ticks), 34 (serialize fields in defined order)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Determinism/**`, `Tests/Relay.Sim.Tests/Determinism/**`

**Stays out of:** Everything else in Sim

**Blocked by:** none

**Done when:**
1. `RandomStream(seed, streamName)` gives the same numbers for the same seed and name, forever. Expected values are written in the test. → `RandomStreamTests.Known_values`
2. Drawing from one stream never changes another. → `RandomStreamTests.Streams_are_independent`
3. `Next(bound)` has no bias from a plain remainder, and rejects a bound of zero or less. → `RandomStreamTests.Bound_is_unbiased_and_checked`
4. `StateHasher` takes ints, longs, bools and lengths, and returns a 64-bit checksum. Known values are in the test. Order matters. → `StateHasherTests.Known_values`, `StateHasherTests.Order_changes_the_result`
5. Nothing uses `GetHashCode` or anything that differs between runs. → `StateHasherTests.Same_result_in_a_new_process`

**Must-hold:** 2
