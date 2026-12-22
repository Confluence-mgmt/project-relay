## T-068 Camps that bite and break

**User:** The jungle can kill me, and a perfect block brings the beast to its knees.

**Lane:** parallel

**Machine:** cloud

**Spec:** 09, 10, 32, `docs/design/PACE.md` (Camps), RULINGS R41, R42, R57, R58, R82, R83, R89

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Camps/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Camps/**`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Tests/Relay.Sim.Tests/Camps/**`, `Tests/Relay.Sim.Tests/Heroes/**`

**Stays out of:** Gold, lanes, the Smith, server, protocol

**Blocked by:** T-059, T-064, T-065

**Good to know:** Kite clears unhurt by circling at 4.5 m, well inside the edge (Fang 15.4 s, Shell 18.1 s with 0 damage, Ember 19.0 s), so the edge alone does not stop him. Fang bites within 2.8 m and stands still during its tell, or he is beaten for free by stepping 0.2 m back. New HP, damage and tells, abilities hit camps in full except Braum's Q with 180%, the break, the tight leash (R89), fair ties. Kite was not measured, so measure him: he clears fastest today and holds camps at their edge.

**Done when:**
1. HP, damage and tells of all three camps. → `CampTests.Numbers`
2. A perfect block breaks the camp for 60 ticks, double damage from everyone, a thief too. → `CampsAliveTests.A_perfect_block_breaks_it`
3. The leash of R89, with the numbers in PACE.md: hold it only from close by, a step too far and it goes home, heals and cannot be hurt. → `CampsAliveTests.The_edge_and_its_patience`
4. A tie never favours a colour. → `CampTests.Fair_ties`
5. First round for each hero within 10% of Jinwoo's time, with the health it leaves written down. → `HeroRouteTests.First_round_of_every_hero`

**Must-hold:** 2
