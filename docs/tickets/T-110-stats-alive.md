## T-110 Stats and levels alive in the match

**User:** I gain levels beside dying minions, my numbers grow, and armor protects me.

**Lane:** serial

**Machine:** cloud

**Spec:** 05, 08, `docs/design/STATS.md`, the list in pull request 91, RULINGS R79 to R81, R105, R117, R118

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/**`, `Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs`, `Game/Packages/com.relay.protocol/**`, `Server/Relay.Server/**`, `Tools/Relay.Tools/**`, `docs/design/STATS.md`, and the tests beside them. In Unity only the lines that show the rank

**Stays out of:** Items, trees, everything else in Unity

**Blocked by:** T-069, T-086, T-092, T-102, T-103, T-095, T-097, T-098, T-109, T-116, T-118, T-119, T-122

**Good to know:** two pull requests. This one: measure first (after T-092, T-069, T-103, T-086), then level and sheet on the hero, then hits with their kind, armor and growing units, the client in step. T-112 does time and the client's prediction.

**Done when:**
1. Ranks bought by gold are gone, levels come from experience, gold is kept to be spent. → `LevelTests`
2. All damage goes through armor and magic resist, all three heroes as in STATS.md. → `CombatTests`
3. Duels, jungle rounds and 3v3 stay near today's numbers, matrix and playtest again. → `docs/design/STATS.md`
4. Level and experience in the snapshot, the client in step. → `PredictionTests`

**Must-hold:** 1, 2
