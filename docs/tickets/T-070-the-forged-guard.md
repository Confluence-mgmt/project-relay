## T-070 The Forged Guard

**User:** We claimed the Smith, and for one minute our perfect blocks throw the blow back.

**Lane:** serial

**Machine:** cloud

**Spec:** 10, `docs/design/PACE.md` (Forged Guard), RULINGS R42, R84, R86

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Tests/Relay.Sim.Tests/Combat/**`

**Stays out of:** Smith rules, protocol, Unity

**Blocked by:** T-069, T-110, T-112, T-123, T-131

**Good to know:** never played, only thought through. It is ours, so it must feel great and be easy to answer: a cheap jab eats the guard. Measure it with bots before it stays.

**Done when:**
1. A block of an enemy hero's hit sends the return after 14 ticks, for 60 s or until death. → `ForgedGuardTests.Throws_it_back`
2. A return can be blocked and never makes another one. A minion or camp eats the guard without one. → `ForgedGuardTests.No_chains`
3. Bot matches with and without it: who wins more, how often it decides a fight. → `ForgedGuardTests.Not_a_coin_flip`

**Must-hold:** 2
