## T-026 Parries, shields and control

**User:** A well-timed W blocks the hit, and only that hit.

**Lane:** parallel

**Machine:** cloud

**Spec:** 05 (common combat rules), 12 (W), 14 (W windows), 38, tests T04 to T06

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Tests/Relay.Sim.Tests/Combat/**`

**Stays out of:** World, Casting, Projectiles

**Blocked by:** T-023

**Good to know:** `ResolveHits` must sort hits by time, then cast id, then target id. Blocking less than 75 damage gives no bonus and removes an older one. In a test, get an `ImpactTime` from `Sweep.TryHit`, because its constructor is internal. the contract is the comment in `World/Stages.cs`. `TestWorlds.JinwooWithAbilities()` has the section 12 numbers. Expired things are gone before your stage runs, so never compare end ticks. Set `AttackerBp` and `ToSource` on basic hits. Heroes with a `Cast` or a stun do not attack. Give one method that adds shields and one that gives walking speed, for T-027 to use.

**Done when:**
1. T04: guard on tick 100 fails at 99, works at 100 and 105, fails at 106. In at 60°, out at 61°. → `GuardTests.T04_window_and_angle`
2. T05: 74, 75, 299, 300 and 900 blocked give 0, 10, 30, 40 and 40 percent, gone after 210 ticks. → `GuardTests.T05_blocked_damage_becomes_power`
3. T06: two hits on one tick, one is blocked and one lands. → `GuardTests.T06_one_guard_one_hit`
4. Shields break oldest-expiring first and never total more than 30% of max HP. → `ShieldTests.Oldest_first_and_capped`
5. The strongest slow wins, each keeps its own end, and speed never drops below half. Root, stun and push follow section 05. → `StatusTests.Section_05_rules`
6. All T-007 tests still pass unchanged.

**Must-hold:** 2, 3
