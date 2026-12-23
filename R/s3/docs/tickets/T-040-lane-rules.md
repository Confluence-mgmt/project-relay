## T-040 Lane minions and towers as plain rules

**User:** Minions, gates and cores pick their targets, shoot and take damage the way section 07 says, on both sides alike.

**Lane:** parallel

**Machine:** cloud

**Spec:** 07, 32, 38 (lane and structure rulings), test T13

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Lanes/**`, `Tests/Relay.Sim.Tests/Lanes/**`

**Stays out of:** World, Combat, Projectiles, Movement, Loop, `Sim/Match` (waves, gold and results are T-035's), routes on the map. Nothing calls these rules yet

**Blocked by:** none

**Good to know:** follow the shape of `Sim/Match` and `Sim/Smith`: small states of their own plus functions that take plain values and give back the next state and what happened. No `WorldState`. Walking is a wish ("along the road", "to this unit", "back to the road"), because the map owns the way. Ranged shots are shots, so only say when one leaves and at whom. About 60 minions can be alive at once, so choosing targets must be cheap.

**Done when:**
1. The numbers of all three minions, the gate and the core match section 07's table. → `LaneTests.Numbers_of_section_07`
2. The places of a wave's units at the spawn are exact, for both roads and teams. → `LaneTests.Wave_line_up`
3. A minion picks its target by section 07's priority within 6 m, then nearest, then id, and helps an allied hero for 2 s. → `LaneTests.Minion_targets`
4. It returns to the road after more than 7 m of pursuit and never goes into the jungle. → `LaneTests.Gives_up_the_chase`
5. Attack periods, reach and the siege ram's double damage to structures are exact. → `LaneTests.Attacks`
6. A gate and a core prefer minions, then the nearest hero, and switch for 2 s to a hero who damages a defender in range. → `LaneTests.Structure_targets`
7. T13: without an opposing wave within 9 m a gate takes 15% of basic damage, with one it takes all of it. The core is immune until one friendly gate has fallen. → `LaneTests.T13_escort_and_core`
8. The fountain heals 20% of maximum HP a second and deals 500 a second to enemies, every half second. → `LaneTests.Fountain`
9. States can be copied and added to the checksum, and mirrored play gives mirrored results. → `LaneTests.Mirror_and_state`
10. Choosing targets for 60 minions, 6 heroes and 6 structures stays far below a tick. The work is counted, not only timed. → `LaneTests.Cheap_enough`

**Must-hold:** 2
