## T-025 Shots that fly and hit

**User:** You can dodge a shot, and it hits what it touches.

**Lane:** parallel

**Machine:** cloud

**Spec:** 05 stage 3, 11 (standard shot), 38 (projectile rules)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Projectiles/**`, `Tests/Relay.Sim.Tests/Projectiles/**`

**Stays out of:** World, Combat, Casting

**Blocked by:** T-023

**Good to know:** sorting hits by time is T-026's part, in `ResolveHits`. Here, check the `Time` values. In a test, get an `ImpactTime` from `Sweep.TryHit`, because its constructor is internal. the contract is the comment in `World/Stages.cs`. `TestWorlds.JinwooWithAbilities()` has the section 12 numbers. Expired things are gone before your stage runs, so never compare end ticks. A shot already flies on the tick it is fired. Sweep it against each hero's `StartPositions` to `Position`. A hit at the same moment as the wall still counts.

**Done when:**
1. A shot sweeps its full width against moving heroes, and hits sort by time, cast id, then target id. → `ProjectileTests.Hits_in_time_order`
2. It stops at walls, at the first target or at full range, as its definition says. A piercing shot hits each target once. → `ProjectileTests.Stops_where_it_should`
3. No shot passes through a target at any speed up to 60 m/s. → `ProjectileTests.No_tunnelling`
4. A shot already flying survives its owner's death. → `ProjectileTests.Outlives_its_owner`
5. Mirrored setups give mirrored hits. → `ProjectileTests.Mirror_is_fair`

**Must-hold:** 2
