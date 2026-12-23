## T-054 A match that ends

**User:** Destroy the core and win, or fight for the ring in overtime.

**Lane:** parallel

**Machine:** cloud

**Spec:** 07 (victory, closing clock), 32, RULINGS R24

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Ending/**`, `Tests/Relay.Sim.Tests/Ending/**`

**Stays out of:** Lanes, camps, gold, server, Unity

**Blocked by:** T-050

**Done when:**
1. Core at zero ends the match on that tick, and nothing pays or hurts afterwards. → `EndingTests.Core_falls`
2. No structure takes damage from 15:00 on, also not from shots in the air. → `EndingTests.Fifteen_minutes`
3. Ring capture, contest and the draw at 16:00 in the real loop. → `EndingTests.Overtime`
4. Swapping the teams swaps the result. → `EndingTests.No_side_has_an_edge`

**Must-hold:** 2
