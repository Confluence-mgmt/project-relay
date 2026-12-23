## T-004 World state, commands and events

**User:** Every part of the game agrees on what a hero, an order and a hit are.

**Lane:** serial

**Machine:** cloud

**Spec:** 05, 11 (Jinwoo row only), 21 (Command and CombatEvent fields), 23, 24, docs/ARCHITECTURE.md

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Tests/Relay.Sim.Tests/World/**`

**Stays out of:** The stages themselves (T-005 to T-007) and the loop (T-010)

**Blocked by:** T-001, T-002

**Good to know:** the seed is `ulong`. Every hero needs a real starting facing, because an empty `Direction` points nowhere. Random streams are classes: clone and hash them with their own methods. Call `AddLength` before every list. Positions carry a movement remainder (RULINGS R9).

**Done when:**
1. `HeroDef` holds HP, speed in mm per second, radius, and a basic attack (damage, range, period, windup, projectile speed, all whole numbers). `Jinwoo` test values: 1200, 5500, 500, and 100 / 2000 / 30 / 6 / 0. → `HeroDefTests.Jinwoo_matches_section_11`
2. `WorldState` holds the tick, seed and heroes in an array ordered by entity id, with six seats, two teams and the starting spots from section 06. → `WorldStateTests.Six_seats_in_fixed_order`
3. `Command` has seat, sequence, client tick, verb, optional target, aim X and aim Y. Verbs for now: move, attack target, stop, hold. It has no field that states a result. → `CommandTests.No_outcome_fields`
4. `SimEvent` has tick, event number, cast id, source, target, kind, amount and flags, and its number always goes up. → `SimEventTests.Numbers_increase`
5. `WorldState.WriteTo(StateHasher)` covers every field that affects play. The test changes each field in turn and expects a different checksum. → `WorldStateTests.Every_field_changes_the_checksum`
6. `WorldState.Clone()` shares nothing with the original. → `WorldStateTests.Clone_is_independent`
7. The stage interfaces that T-005, T-006 and T-007 fill in are declared here, with a comment that says what each may change.

**Must-hold:** 2, 3
