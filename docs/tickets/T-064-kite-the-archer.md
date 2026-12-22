## T-064 Kite the archer

**User:** Play Kite with every button: a piercing arrow, a turn that blocks, a vault, and the long rail shot.

**Lane:** parallel

**Machine:** cloud

**Spec:** 10, 11, 12, 14 (Kite), 37, 38 (Kite row, W rules), RULINGS R16, R20, R21, R33 to R39, R44, R59, R66

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Game/Packages/com.relay.core/Runtime/Sim/Projectiles/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/AbilityDef.cs`, `Game/Packages/com.relay.core/Runtime/Sim/World/HeroState.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/**`, `Tests/Relay.Sim.Tests/Casting/**`, `Tests/Relay.Sim.Tests/Heroes/**`, `Tests/Relay.Sim.Tests/Projectiles/**`

**Stays out of:** Skill trees (T-062 settles them first), unit stages, protocol, server, Unity

**Blocked by:** T-056, T-060, T-065

**Good to know:** settings of abilities, not code for one hero. New here: a shot with one damage for the first target and another for the rest, a shot that hits minions and camps with its share against camps, a shot that stops at the first enemy unit, a guard whose success gives speed, a next basic with more reach. Ranged basics exist since T-042. From the camp review: a camp can be held at the edge of its leash for less damage, and an archer may gain most, so measure it. What the client needs to know about a waiting stronger basic goes into the report for the snapshot.

**Done when:**
1. Q: pierces to 10 m, 145 to the first and 95 to every later target, stops at terrain, a guard stops it for the guarded one only. → `KiteTests.Thread`
2. W: one frontal hit negated, then 25% speed for 1 s. → `KiteTests.Turn`
3. E: 3.8 m in 8 ticks, the next basic within 2 s reaches 1 m further. → `KiteTests.Vault`
4. R: 14 m line for 0.8 s, then 310 to the first enemy, minions and camps stop it. → `KiteTests.Rail`
5. Random play with Kite, Braum and Jinwoo on both sides replays and stays mirrored. → `KiteTests.Random_play_replays`

**Must-hold:** 2
