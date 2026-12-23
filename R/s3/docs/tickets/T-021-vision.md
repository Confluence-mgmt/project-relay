## T-021 What each team can see

**User:** Walls and brush hide enemies fairly.

**Lane:** parallel

**Machine:** cloud

**Spec:** 06 (walkable mask and sight), 21 (server owns visibility), 38 (walls, brush)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Vision/**`, `Tests/Relay.Sim.Tests/Vision/**`

**Stays out of:** World state, protocol, the real map

**Blocked by:** none

**Done when:**
1. A viewer sees a point inside its radius, edge included, unless a wall rectangle crosses the line between them. → `VisionTests.Radius_and_walls`
2. Someone in brush is hidden from viewers outside that patch, except within 2 m. Viewers in the same patch see normally. → `VisionTests.Brush_hides_except_close`
3. Attacking from brush reveals for 45 ticks to enemies who have the range. → `VisionTests.Attack_reveals`
4. Team vision is the union of its viewers and does not depend on their order. → `VisionTests.Team_union`
5. The mirrored setup gives the mirrored answer for 10,000 random cases. → `VisionTests.Mirror_is_fair`
6. Whole numbers only, and a line that just touches a wall corner is settled one stated way. → `VisionTests.Corner_touch_rule`

**Must-hold:** 2, 3
