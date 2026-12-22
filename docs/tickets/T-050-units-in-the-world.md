## T-050 Minions, towers and camps exist in a match

**User:** A match can hold everything section 07 and 09 describe, and heroes can hit it.

**Lane:** serial

**Machine:** cloud

**Spec:** 05, 07, 09, 11, 32, 38

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Game/Packages/com.relay.core/Runtime/Sim/Projectiles/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/Casting/CastingStage.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, `Tests/Relay.Sim.Tests/World/**`, `Tests/Relay.Sim.Tests/Combat/**`, `Tests/Relay.Sim.Tests/Projectiles/**`, `Tests/Relay.Sim.Tests/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/Intake/CommandIntake.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/ReplayRecorder.cs`, `Game/Packages/com.relay.core/Runtime/Content/Map/CrossroadsMap.cs`, `Game/Packages/com.relay.core/Runtime/Content/Map/CrossroadsField.cs`, `Game/Packages/com.relay.core/Runtime/Content/Map/MatchMaps.cs`, `Tests/Relay.Content.Tests/Map/MatchMapsTests.cs`, `Tests/Relay.Sim.Tests/Heroes/Jinwoo/JinwooTests.cs`, `docs/UNITS.md`, `docs/RULINGS.md`

**Stays out of:** Who spawns when and what units decide (T-051, T-052), gold (T-053), server, protocol, Unity

**Blocked by:** T-045, T-046, T-055

**Good to know:** this is the contract that T-051 to T-054 build on side by side, so its shape matters more than its size. The rules already exist as plain functions in `Sim/Lanes`, `Sim/Camps`, `Sim/Match` and `Sim/Smith`: read their "for the ticket that connects this" notes in docs/ROADMAP.md. Ids of a wave are given foremost first, the same for both teams. Fallen gates stay in the list. A match without units must behave and cost as today. Look at how other deterministic games lay out many simple units.

**Done when:**
1. The world has lists of minions, structures and camps with their own small state, in the copy, the checksum and the replay. → `UnitWorldTests.Every_unit_field_changes_the_checksum`
2. A hero can attack a unit by id with basics, Q, the dragon where the spec allows it, and following shots, and each unit takes damage by its own rules (escort, immunity, rank and blocks). → `UnitCombatTests.Heroes_hit_units`
3. Units can hit heroes, and only what section 12 allows gives parry power. → `UnitCombatTests.Units_hit_heroes`
4. New empty stages for spawning, lane thinking, camp thinking and match end are called in the order of section 05, each with one owner. → `LoopOrderTests.Stages_run_in_order`
5. Shared sight: heroes, minions and structures see with their own radius through one rule. → `TeamSightTests.Everyone_who_sees`
6. 60 minions, 6 camps and 6 structures standing in a match cost under 1 ms a tick in a debug build on GitHub, and allocate nothing. → `UnitWorldTests.A_full_field_is_cheap`

**Must-hold:** 2
