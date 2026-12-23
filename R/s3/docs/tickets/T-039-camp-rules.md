## T-039 Jungle camps as plain rules

**User:** Fang, Shell and Ember fight, chase, give up and come back the way section 09 says, on both halves alike.

**Lane:** parallel

**Machine:** cloud

**Spec:** 09, 14 (camp multipliers), 32, 38 (camp and jungle rulings), test T13

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Camps/**`, `Tests/Relay.Sim.Tests/Camps/**`

**Stays out of:** World, Combat, Projectiles, Movement, Loop, routes, gold. Nothing calls these rules yet

**Blocked by:** none

**Good to know:** follow the shape of `Sim/Match` (and of `Sim/Smith` on branch `claude/T-038-smith-rules`): a small state of its own plus functions that take plain values and give back the next state and what happened. No `WorldState`. Movement is a wish ("walk to this point at 3 m/s"), because walls belong to the map. Ember's bolt is a shot, so here only say when it leaves and at whom. The killer's gold is T-035's.

**Done when:**
1. The numbers of all three camps match section 09's table. → `CampTests.Numbers_of_section_09`
2. First spawn at 00:10, and each camp comes back 90 s after its own death. → `CampTests.Every_spawn_of_a_match`
3. A camp attacks nobody first. It then follows the highest damage of the last 4 s inside the leash, nearest and then lowest id on ties. → `CampTests.Picks_its_target`
4. Each attack pattern has its exact period, tell and reach, and can be avoided as section 09 says. → `CampTests.Attack_patterns`
5. Dragged more than 7 m from home, or 2 s without a valid target, it walks home at 6 m/s, cannot be hurt on the way, and is full on arrival. → `CampTests.Gives_up_and_heals`
6. A kill restores 12% of the killer's maximum HP, never above the maximum. → `CampTests.Kill_restores`
7. Each team knows a camp's timer only after seeing it die. An empty camp nobody saw die shows unknown. → `CampTests.Timers_are_earned`
8. The section 09 route fixture comes out at its written times, with hits of 100 a second and 5 s walks. → `CampTests.First_route_fixture`
9. The state can be copied and added to the checksum, and mirrored play gives mirrored results. → `CampTests.Mirror_and_state`

**Must-hold:** 2
