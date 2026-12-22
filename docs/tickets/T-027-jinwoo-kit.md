## T-027 Jinwoo's full kit

**User:** Play Jinwoo with every button, before skill trees.

**Lane:** serial

**Machine:** cloud

**Spec:** 12, 13 (reference ledger), 38 (Jinwoo rulings), tests T07 and T08

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Tests/Relay.Sim.Tests/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/**`, `Tests/Relay.Sim.Tests/Heroes/Jinwoo/**`, `Game/Packages/com.relay.core/Runtime/Sim/Intake/**`, `Tests/Relay.Sim.Tests/Intake/**`, `Game/Packages/com.relay.core/Runtime/Sim/Movement/**`, `Tests/Relay.Sim.Tests/Movement/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Tests/Relay.Sim.Tests/World/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/ReplayFile.cs`, `Tests/Relay.Sim.Tests/Loop/**`

**Stays out of:** Projectiles and Combat, except for a fix the pull request explains. Casting, Intake, Movement and World change only as far as joining the parts needs

**Blocked by:** T-024, T-025, T-026

**Good to know:** take over the review notes from T-024: `UpdateCast` sets `DashStopped` too early for R21, and nothing tests one cast per tick when a refused order sits between two casts (W, W, Q on one tick gives one start and two Busy). Pass `new ProjectileStage()` to `Simulation`. A new `CastRefusalReason` or `RejectReason` needs a case in `OrderRefusedMessage.ReasonOf`. a hero with a `BufferedCast` starts no new basic (RULINGS R20). Add that to `CombatStage.UpdateAttacks` and correct the comments on `StartCasts`, `UpdateAttacks` and `BufferedCast` in World. Use `HeroEffects.WalkingSpeed` in `Move`, still check `CanWalk`, and add shields only through `HeroEffects.GiveShield`. The casting stage is `CastingStage`. for the ultimate, an unlock tick on `AbilityDef` that sets the first `NextCastTick` is enough. It must be saved in `ReplayFile` with a higher `FormatVersion`, because a world changed by hand cannot be recorded. `CommandIntake` refuses the cast verbs, `MovementStage.ApplyOrders` throws on them and `Move` ignores slows. Fix all three here, and move the `IntakeTests` row that calls verb 5 unknown to 9. `HeroDef.Jinwoo` stays without abilities; the real kit lives in its own folder. this changes how a match plays, so bump `RulesVersion.Current`. T-024 to T-026 leave that to this ticket.

**Done when:**
1. T07: the reference ledger reads 1300, 880, 600, 460, 160, 0. → `JinwooTests.T07_reference_ledger`
2. T08: 540 to 240 survives, 539 to 239 is executed, a blocked dragon changes nothing. → `JinwooTests.T08_execute_edge`
3. Q hits on ticks 5, 14, 23, 32 and 48, the last with more reach, and returns control at 57. → `JinwooTests.Hundred_fists_timing`
4. R slides 2 m from tick 6 to 24, releases at 27 and returns control at 45. → `JinwooTests.Dragon_kick_timing`
5. R is refused before 01:30 of match time (section 08), and a test or practice match can unlock it. → `JinwooTests.Ultimate_unlocks_at_ninety_seconds`
6. Dashing twice at someone you are attacking works when the second E comes a little early. → `JinwooTests.Early_second_dash_beats_the_basic`
7. 10,000 random ticks with abilities replay to the same checksums, and the mirror match is fair. → `JinwooTests.Random_play_replays`

**Must-hold:** 2, 3
