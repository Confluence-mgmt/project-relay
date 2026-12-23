## T-123 Buying in a match

**User:** I buy at the fountain, my numbers grow, and the enemy sees my items but not my gold.

**Lane:** serial

**Machine:** cloud

**Spec:** 08, `docs/design/ITEMS.md`, RULINGS R94, R105, R115

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/**`, `Game/Packages/com.relay.protocol/**`, `Game/Packages/com.relay.client/**`, `Server/Relay.Server/**`, `Tools/Relay.Tools/**` and the tests beside them

**Stays out of:** passives of items, Unity

**Blocked by:** T-109, T-110, T-112, T-113

**Done when:**
1. Buy, sell, undo and next part, only at the own fountain or dead, refused with a reason otherwise. → `BuyingTests`
2. Items count in the sheet, the copy, the checksum and the replay. → `BuyingTests.Plays_back_the_same`
3. Enemies see items, never gold. → `ServerSecrecyTests`
4. Bots buy the recommended build, and length and balance are measured again. → `docs/design/ITEMS.md`
- With 12 armor a minute for gates, a hero's hit on a gate in a running match does less at 10:00 (review of T-110).

**Must-hold:** 1, 3
