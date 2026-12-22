## T-005 Command intake

**User:** Clicks are obeyed once, in a fair order.

**Lane:** parallel

**Machine:** cloud

**Spec:** 05 stage 1, 22 (60 per second, burst 90), 32 (rejections), 38 (order of accepted commands)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Intake/**`, `Tests/Relay.Sim.Tests/Intake/**`

**Stays out of:** World contracts (T-004), Movement, Combat

**Blocked by:** T-004

**Good to know:** the full contract is in `World/Stages.cs`. An attack order on an ally is refused here as `TargetIsAlly`. Repeated packets cost nothing against the rate limit, because honest clients resend every order twice.

**Done when:**
1. Commands come out ordered by accepted tick, then seat, then sequence, whatever order they arrived in. → `IntakeTests.Order_is_tick_seat_sequence`
2. A repeated or older sequence number for a seat is dropped and has no effect. → `IntakeTests.Repeats_do_nothing`
3. A sequence from one seat never blocks another. → `IntakeTests.Seats_are_independent`
4. Over 60 commands per second with a burst of 90, the extra ones are dropped and counted. → `IntakeTests.Rate_limit`
5. An unknown verb, a missing target or an aim outside the map is rejected with a named reason. → `IntakeTests.Rejections_name_a_reason`

**Must-hold:** 2, 3
