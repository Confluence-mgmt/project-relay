## T-023 World state for abilities

**User:** The shared shape of abilities, shots, shields and effects.

**Lane:** serial

**Machine:** cloud

**Spec:** 05, 12, 37 (data contracts), 38 (shared execution, final interaction defaults), 23 (example record)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Tests/Relay.Sim.Tests/World/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/ReplayFile.cs`, `Tests/Relay.Sim.Tests/Loop/**`

**Stays out of:** The stages that fill these in (T-024 to T-027)

**Blocked by:** T-010, T-011

**Good to know:** bump `RulesVersion.Current`. If `HeroDef` or `Command` gains a number, add it to `ReplayFile` and raise its `FormatVersion`. a dead hero's cast, buffered order and guard must be cleared where the loop closes a tick. New fields go into the mirror test by hand. T19 pins one checksum, which will change here on purpose.

**Done when:**
1. Heroes gain cooldowns, charges with series recharge, current cast, one buffered order, shields in expiry order, statuses, guard window, damage buff and the tick a brush reveal ends (0 at the start, see RULINGS R14). Every value is in ticks, millimetres or basis points. → `WorldStateTests.Every_field_changes_the_checksum`
2. Projectiles live in an array ordered by id, with owner, cast, path, width, speed and what they may hit. → `ProjectileStateTests.Ordered_by_id`
3. New verbs cast Q, W, E and R with an aim, and carry no outcome. → `CommandTests.No_outcome_fields`
4. New events cover cast start, release, cancel, block, shield, status and execute. → `SimEventTests.Numbers_increase`
5. The stage contract says who may write each new field, and in which order things happen inside a tick, following section 05.
6. All earlier tests pass unchanged, except known checksum values, which are listed in the pull request.

**Must-hold:** 2, 3
