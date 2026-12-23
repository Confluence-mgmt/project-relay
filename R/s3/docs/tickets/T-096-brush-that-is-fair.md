## T-096 Brush that is fair

**User:** A bush is a place to surprise someone, not a place to shoot from all match long.

**Lane:** parallel

**Machine:** cloud

**Spec:** 06, RULINGS R13, R14, R32, R39, `docs/VISION.md` point 6

**Owns:** `Game/Packages/com.relay.core/Runtime/Content/Map/**`, `Game/Packages/com.relay.core/Runtime/Sim/Vision/**`, `Tests/Relay.Sim.Tests/Vision/**`, `Tests/Relay.Content.Tests/**`, `docs/design/BRUSH.md`

**Stays out of:** Bots, heroes, Unity

**Blocked by:** none

**Good to know:** Michael: enemy bots "were like hiding in bushes. It seems like there's a lot of bushes. It seems too abusable." We have four patches, 6 by 3 m, two on each lane, on the way from the jungle to the lane, close enough that Kite can shoot into the lane from inside. No bot has a plan to hide, so find out why they stand there. An attack reveals for 1.5 s.

**Done when:**
1. Measured with today's bots: how long heroes stand in brush, how many hits on heroes start there, how many deaths. → `docs/design/BRUSH.md`
2. How League and Dota place brush and trees along lanes and in the jungle, what reveals, how they stop abuse, with sources. → `docs/design/BRUSH.md`
3. Fewer or better placed patches: an ambush out of the jungle stays possible, shooting into the lane from inside does not. The map stays mirrored. → `MapTests`
4. If the reveal needs to change, with a test. → `VisionTests`
5. The same measurement again, before and after in one table. → `docs/design/BRUSH.md`

**Must-hold:** none
