## T-105 Kite's Turn without split-second timing

**User:** Kite spins, the first hit slides off her, and she is gone.

**Lane:** serial

**Machine:** cloud

**Spec:** 14, `docs/design/GUARD.md`, RULINGS R74, R101, R109

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Tests/Relay.Sim.Tests/Heroes/Kite/**`, `docs/design/GUARD.md`

**Stays out of:** Jinwoo's and Braum's numbers

**Blocked by:** T-086, T-110, T-112, T-123, T-131

**Done when:**
1. As lines 6 to 8 of GUARD.md. → `KiteTests.Turn`
2. Her body and the spin show where the player pointed, from the tick of the press. → `KiteTests.Turn_follows_the_cursor`
3. Matrix, jungle round, 3v3: nobody above 60 in 100. → `docs/design/MATRIX.md`

**Must-hold:** none
