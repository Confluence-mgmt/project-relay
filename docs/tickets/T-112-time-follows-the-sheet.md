## T-112 Attack speed and haste follow the sheet

**User:** With more attack speed I hit faster at once, and with haste my buttons come back sooner, without a stutter.

**Lane:** serial

**Machine:** cloud

**Spec:** 05, 21, `docs/design/STATS.md`, RULINGS R105

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/**`, `Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs`, `Game/Packages/com.relay.protocol/**`, `Tools/Relay.Tools/**` and the tests beside them

**Stays out of:** Items, trees, Unity

**Blocked by:** T-110, T-127

**Done when:**
1. Attack speed with hundredths of a tick, the windup fixed when it starts, haste on the next cooldown. → `AttackPaceTests`
2. The client predicts all of it with the same sheet. → `PredictionTests`
3. Bots, matrix and duel tools read the sheet. Duels, 3v3, first jungle round and matrix again. → `docs/design/STATS.md`

**Must-hold:** 2
