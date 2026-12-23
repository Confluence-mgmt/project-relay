## T-145 No dash that never comes

**User:** When my dash is not ready yet, I am never thrown back almost four metres.

**Lane:** serial

**Machine:** cloud

**Spec:** 14, 21, `docs/design/PING.md`, T-116

**Owns:** `Tests/Relay.Client.Tests/RefusedPressTests.cs`, and the few lines of `OwnHero` and `OwnOrder` it needs

**Stays out of:** the clock (T-116), rules

**Blocked by:** T-116

**Good to know:** found in the review of T-116, one moment in 36 random matches, at 30 and at 140 ms on a clean line. He presses E a tick before the charge is back; the server refuses, the client dashes and is put back, up to 3.9 m. Probable cause, not proven: the refusal comes before the snapshot, and `OwnHero.Hear` drops it because nothing waits yet. Likely fix: remember the number of a refused order. The case: `/tmp/T-116-reviewer/ZzPlain.cs`, Jinwoo, seed 5, step 56.

**Done when:**
1. The case is a red test first, then green, at 30, 80 and 140 ms. → `RefusedPressTests`
2. 200 random matches: no correction of more than 0.5 m on a clean line, or each one explained. → `RefusedPressTests`, `docs/design/PING.md`
3. A new stun ends the waiting, with a test (missing until now). → `RefusedPressTests`

**Must-hold:** none
