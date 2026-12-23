## T-038 The Smith's clock, seals and claim as plain rules

**User:** The Smith appears, strikes, breaks and is claimed exactly on time, and no side has an edge.

**Lane:** parallel

**Machine:** cloud

**Spec:** 10, 07 (closing clock), 32, 38 (Smith and overtime rulings), tests T11, T12 and T24

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Smith/**`, `Tests/Relay.Sim.Tests/Smith/**`

**Stays out of:** World, Combat, Projectiles, Loop, minions, the look of the boss. Nothing calls these rules yet

**Blocked by:** none

**Good to know:** a small state of its own plus functions that take plain values (tick, hero id, team, place, alive, blocked) and give back the next state and what happened. No `WorldState`. Flying waves are shots, so here only say when a wave or a return leaves, from where and in which direction. The bonus ram is a normal ram (RULINGS R6). The last spawn is 11:30, and it expires at 12:06 (R5).

**Done when:**
1. For every tick of a match: warnings, spawns at 02:30, 05:30, 08:30 and 11:30, windups at +4, +16 and +28 s, and the expiry at +36 s. → `SmithTests.Every_tick_of_a_match`
2. The aim follows the nearest living hero in the pit until the last 14 ticks, then stays fixed even if the target leaves or dies. With nobody in the pit the windup is skipped and spent. Distance ties go to the lowest id. → `SmithTests.Aim_locks`
3. A perfect block breaks one seal and sends a return 14 ticks later along the direction given at the block. Only the first defender counts, and the return never breaks a seal. → `SmithTests.T11_two_guards_one_seal`
4. After the second seal he kneels and pending strikes are cancelled, but the second return still leaves. → `SmithTests.Kneels_after_two`
5. A claim takes 2 s within 3 m. Damage from an enemy hero, displacement, death, moving, letting go of F or casting breaks it. An enemy standing near does not. → `SmithTests.Claim_and_interrupts`
6. A claim that completes on the last tick before expiry counts, and one on the expiry tick does not. → `SmithTests.T24_last_tick`
7. Two claims completing on one tick go to the earlier start, then the lowest id, and each such tie is reported with its teams. → `SmithTests.Ties_are_reported`
8. The award gives one ram for the next wave whose spawn tick is strictly later, in the lane chosen by the last ping, or else the lane with the least road left, ties to upper. → `SmithTests.One_ram_in_the_right_lane`
9. The state can be saved, copied and added to the checksum, and swapping the teams swaps the outcome except where the lowest id decides. → `SmithTests.Mirror_and_state`

**Must-hold:** 2
