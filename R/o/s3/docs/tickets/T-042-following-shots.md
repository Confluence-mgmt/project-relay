## T-042 Shots that follow their target

**User:** Kite's arrows chase the hero they were shot at, and can be parried.

**Lane:** serial

**Machine:** cloud

**Spec:** 05, 11 (shared defaults), 38 (shared execution)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Projectiles/**`, `Tests/Relay.Sim.Tests/Projectiles/**`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Tests/Relay.Sim.Tests/Combat/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Tests/Relay.Sim.Tests/World/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Tests/Relay.Sim.Tests/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, `Tests/Relay.Sim.Tests/Replay/ReplayTests.cs`

**Stays out of:** Hero kits, Server, wire format (no new event kinds), gates and minions

**Blocked by:** T-041

**Good to know:** `BasicAttackDef.ProjectileSpeedMmPerSec` exists and is not used. Today a ranged basic would hit on the release tick. Whether the target can be seen comes from `Sim/Vision`. A hero that teleports in the middle of a tick must not be swept across the map by a shot. If the spec leaves a question open, choose, and name it in the report as a proposed ruling. Bump `RulesVersion.Current`, and change pinned checksums only for that reason.

**Done when:**
1. A basic with a projectile speed leaves on release, follows its target and hits on the exact tick, for 18, 19 and 22 m/s. → `FollowingShotTests.Hits_on_the_exact_tick`
2. It ends without a hit when the target is no longer seen, dies, or after 2 s. → `FollowingShotTests.Gives_up`
3. Walls stop it, brush does not (section 32). → `FollowingShotTests.Walls_stop_it`
4. A perfect block in front stops it, judged by the direction it comes from, and pays the block's reward. → `FollowingShotTests.Can_be_parried`
5. It keeps flying after its owner dies, and keeps the damage bonus from its release. → `FollowingShotTests.Outlives_its_owner`
6. The state can be copied and is in the checksum, and mirrored play gives mirrored results. → `FollowingShotTests.Mirror_and_state`

**Must-hold:** 2
