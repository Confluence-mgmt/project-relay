## T-110 Stats and levels alive in the match

**User:** I gain levels beside dying minions, my numbers grow, and armor protects me.

**Lane:** serial

**Machine:** cloud

**Spec:** 05, 08, `docs/design/STATS.md`, the list in pull request 91, RULINGS R79 to R81, R105, R117, R118

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`

**Stays out of:** Items, trees, protocol beyond what the picture needs, Unity

**Blocked by:** T-069, T-086, T-092, T-102, T-103

**Done when:**
1. Ranks bought by gold are gone, levels come from experience, gold is kept to be spent. → `LevelTests`
2. All damage goes through armor and magic resist, all three heroes as in STATS.md. → `CombatTests`
3. Duels, jungle rounds and 3v3 stay near today's numbers, matrix and playtest again. → `docs/design/STATS.md`
4. The client predicts attack speed, haste and moves with the same numbers. → `PredictionTests`

**Must-hold:** 1, 2
