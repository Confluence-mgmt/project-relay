## T-119 The Smith over the network

**User:** I hold F at the Smith and everyone in the match sees the same claim.

**Lane:** serial

**Machine:** cloud

**Spec:** 10, 17, 21, RULINGS R84, R115, R122

**Owns:** `Game/Packages/com.relay.protocol/**`, `Game/Packages/com.relay.sim/Runtime/Sim/Intake/**`, `Server/Relay.Server/**`, `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Protocol.Tests/**`, `Tests/Relay.Server.Tests/**`, `Tests/Relay.Client.Tests/**`

**Stays out of:** `OwnHero.cs`, `OwnActions.cs`, Unity, the Smith's own rules

**Blocked by:** T-069, T-099, T-103, T-115, T-116, T-106

**Good to know:** `SmithOrders` are not in the replay yet: once people claim, replays would differ. F pressed before he kneels does nothing today.

**Done when:**
1. Claim, let go and the lane ping go from a client to `SmithOrders`; a lane that does not exist is refused. → `ServerSmithTests.Claims_travel`
2. Both teams get his strikes, seals, claim and return, and nothing that only one team may see. → `ServerSmithTests.Both_teams_see_the_same`
3. A match with claims plays back the same from its recording. → `ReplayTests.Claims_are_recorded`
4. F held before he kneels claims as soon as he kneels. → `SmithClientTests.Held_early_counts`
5. The news name who took a hero down. → `ServerNewsTests.The_taker_has_a_name`

**Must-hold:** 1, 2, 3
