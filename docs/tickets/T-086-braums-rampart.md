## T-086 Braum's Rampart

**User:** I raise a wall in front of my friend, and arrows, minions and enemies stop at it.

**Lane:** serial

**Machine:** cloud

**Spec:** 11, 14, 37, 38, RULINGS R35, R50 to R52, R66, R76

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Game/Packages/com.relay.core/Runtime/Sim/Projectiles/**`, `Game/Packages/com.relay.core/Runtime/Sim/Pathing/**`, `Tests/Relay.Sim.Tests/Heroes/Braum/**`, `Tests/Relay.Sim.Tests/Casting/**`, `Tools/Relay.Tools/Matrix/**`

**Stays out of:** Camps, gold, Unity

**Blocked by:** T-068, T-092, T-103, T-126

**Good to know:** his W changes with it, as lines 2 to 5 of `docs/design/GUARD.md` say: the shield goes up, stays up toward the cursor, the first hit is blocked in full, later ones half. The first thing in the game that changes the ground for a while. 0.55 s to raise, 5 m by 0.5 m, across the aim, within 6 m, stands 2.5 s, 170 damage within 1 m of its line, whoever stands in it goes to the nearest clear side. Refused over a core, gate or spawn. Minions find a way around, shots stop. Six long route searches on one tick were slow (T-028): measure. The matrix cannot see walls yet (list in MATRIX.md): it needs scenes with a wall, a third person and the flag "I stand in a wall or cannot get out". A wall nobody sees must not betray itself by how enemies walk.

**Done when:**
1. Raises, stops shots and bodies of both teams, falls, and leaves nothing behind. → `RampartTests.Stands_and_falls`
2. Nobody is ever inside it or pushed into a wall. → `RampartTests.Never_inside`
3. A wave walks around it and lanes stay mirrored. → `RampartTests.The_wave_goes_around`
4. His row in the matrix is clean, duels and 3v3 with it. → `docs/design/MATRIX.md`

**Must-hold:** 2
