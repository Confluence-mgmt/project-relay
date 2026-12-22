## T-060 Braum sweeps, braces and charges

**User:** Play Braum with Q, W, E and his shield bash. His wall comes in the next ticket.

**Lane:** parallel

**Machine:** cloud

**Spec:** 10 (guards), 11, 12, 13, 14 (Braum), 37, 38 (Braum row, W rules), RULINGS R16, R20, R21, R33, R38, R39, R44, R59

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/AbilityDef.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/ReplayFile.cs`, `Tests/Relay.Sim.Tests/Casting/**`, `Tests/Relay.Sim.Tests/Heroes/**`, and changed on the way: `Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/HeroEffects.cs`, `Game/Packages/com.relay.core/Runtime/Sim/World/Stages.cs`, `Game/Packages/com.relay.core/Runtime/Sim/World/TickData.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, `Tests/Relay.Sim.Tests/Combat/UnitCombatTests.cs`, `Tests/Relay.Sim.Tests/World/AbilityDefTests.cs`, `Tests/Relay.Sim.Tests/World/TestWorlds.cs`

**Stays out of:** Rampart (R) and his skill tree, unit stages, protocol, server, Unity

**Blocked by:** T-050, T-055

**Good to know:** new things are settings of an ability, not code for one hero, because Kite, Sable, Vex and Mira need them too: a strike that slows, a strike with its own share of damage against camps (R59, Braum 1.4, Jinwoo's Q too), a guard that is followed by damage reduction with half walking speed, and a dash that stops on the first enemy hero, hurts and stuns. A cast that dashes and walks is refused today. `WalkingBp` exists since T-046. Jinwoo's Q against camps: measure with the first route of T-052 and set the share so that he is within 10% of the written times.

**Done when:**
1. Q: 110 degree arc to 3.2 m, 155 damage, 25% slow for 1.2 s, 1.4 times against camps. → `BraumTests.Sweep`
2. W: 6 tick opening, then 35% less damage from the front on ticks 6 to 29, also after a perfect guard, half speed, nothing reflected. → `BraumTests.Brace`
3. E: 4 m in 9 ticks, stops on the first enemy hero for 100 and a 0.5 s stun, ignores allies, a guard stops both. → `BraumTests.Shoulder`
4. Jinwoo's first route takes 0:28, 0:53, 1:20 within 10%. → `JinwooTests.First_route_times`
5. Random play with Braum and Jinwoo on both sides replays and stays mirrored. → `BraumTests.Random_play_replays`

**Must-hold:** 2
