## T-010 The tick loop

**User:** One simulated match runs from start to finish, the same way every time.

**Lane:** serial

**Machine:** cloud

**Spec:** 05 (resolution order), 26 T19, docs/ARCHITECTURE.md

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Tests/Relay.Sim.Tests/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Game/Packages/com.relay.core/Runtime/Sim/Intake/**`, `Game/Packages/com.relay.core/Runtime/Sim/Movement/**`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`

**Stays out of:** Protocol, Server, Tools. Changes to a stage must be the smallest that joins it up

**Blocked by:** T-005, T-006, T-007

**Good to know:** create `CommandIntake` and call `Accept` exactly once every tick, even when nothing arrived, or the rate limit stops recovering. The combat stage is `CombatStage` and the movement stage is `MovementStage`, both with no arguments. A true mirror swaps the teams too (seat s with seat s + 3). Two heroes walking exactly head-on stop against each other. That is expected. The loop clears a dead hero's windup.

**Done when:**
1. `Simulation.Step(commands)` runs the four stages in section 05's order. → `SimulationTests.Stages_run_in_order`
2. Two heroes walk together, one attacks, HP drops by 100 per hit, and 12 hits kill Jinwoo. → `SimulationTests.Walk_attack_kill`
3. 10,000 ticks of random commands from six seats, run twice from the same seed, give the same checksum every 30 ticks. → `SimulationTests.T19_same_inputs_same_checksums`
4. The mirrored setup gives the mirrored result. → `SimulationTests.Mirror_match_is_fair`
5. 10,000 ticks take under 5 seconds in the check, and the time is in the test's own output. → `SimulationTests.Runs_fast_enough`

**Must-hold:** 2, 3
