## T-056 No attack orders on what you cannot see

**User:** Nobody finds you in the fog by sending an attack order at you.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04 (pursuit stops at the last known position), 06, 32, RULINGS R14, R34, R39

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Intake/**`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, `Tests/Relay.Sim.Tests/Intake/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/HeroState.cs`, `Server/Relay.Server/MatchHost.cs`, `Tests/Relay.Server.Tests/**`, `Tests/Relay.Sim.Tests/Combat/ChaseSightTests.cs`

**Stays out of:** Protocol, map, unit stages, Unity

**Blocked by:** T-050

**Good to know:** use the one rule `TeamSight.Sees`. An unseen target gets the same `MissingTarget` answer as an id that does not exist, or the answer itself gives him away. When sight is lost, he walks to the last place the target was seen but remembers whom he was after (T-029's review: a flicker of 35 ms at the 12 m edge ended a chase for good). The server does this today in `MatchHost.LoseSight`; once the rules do it, that method goes. A windup already running goes on, and the shot gives up by itself (R34). Structures are always seen.

**Done when:**
1. An attack order on an unseen hero, minion or camp is refused exactly like a made-up id. → `IntakeTests.Unseen_looks_like_missing`
2. A chaser who loses sight walks to the last seen place and stops there. → `ChaseSightTests.Walks_to_the_last_seen_place`
3. A target who comes back into sight before the chaser reaches that place is chased again, unless the player gave a new order. At the place the order is over. → `ChaseSightTests.A_flicker_does_not_end_the_chase`
4. Mirrored matches stay fair and random play still replays. → existing tests

**Must-hold:** 2
