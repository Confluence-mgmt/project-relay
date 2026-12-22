## T-024 Casting, cooldowns and the input buffer

**User:** Abilities start when pressed and a slightly early press still counts.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04 (buffer, cancel rules), 11 (shared defaults), 12 (E charges), 38 (shared execution), test T10

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Tests/Relay.Sim.Tests/Casting/**`

**Stays out of:** World, Combat, Projectiles

**Blocked by:** T-023

**Good to know:** the contract is the comment in `World/Stages.cs`. `TestWorlds.JinwooWithAbilities()` has the section 12 numbers. Expired things are gone before your stage runs, so never compare end ticks. Refusals go into `CastRefusals`. Instant W never sets `Cast`. Clamp dashes with `Terrain.StopOf`.

**Done when:**
1. A cast moves through windup, release and recovery on exact ticks, and control returns at the stated tick. → `CastingTests.Phases_on_exact_ticks`
2. Only an order in the last four ticks of recovery is kept, and a newer one replaces it. The gap between two charges of the same ability counts as recovery for that ability (RULINGS R20). → `CastingTests.One_buffered_order`
3. Cooldown starts when the cast is accepted. A stun before release cancels with no refund. → `CastingTests.No_refund_after_commitment`
4. T10: two E charges, nine ticks apart, third refused, charges back at 240 and 480. → `CastingTests.T10_charges_return_in_series`
5. W can cancel an unreleased basic, never a committed Q or R. → `CastingTests.Guard_cancels_basic_only`

**Must-hold:** 2, 3
