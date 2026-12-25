## T-119 The Smith over the network

**User:** I hold F at the Smith and everyone in the match sees the same claim.

**Lane:** serial

**Machine:** cloud

**Spec:** 10, 17, 21, RULINGS R84, R115, R122

**Owns:** `Game/Packages/com.relay.protocol/**`, `Game/Packages/com.relay.core/Runtime/Sim/Intake/**`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/Command.cs`, `Server/Relay.Server/**`, `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Protocol.Tests/**`, `Tests/Relay.Server.Tests/**`, `Tests/Relay.Client.Tests/**`, `Tests/Relay.Sim.Tests/Smith/**`, `Tests/Relay.Sim.Tests/Replay/**`, `Tests/Relay.Tools.Tests/Duel/LostClaimTests.cs`

**Stays out of:** `OwnActions.cs`, Unity, the Smith's own rules

**Blocked by:** T-069, T-099, T-103, T-115, T-116, T-106

**Good to know:** The three orders are verbs on the wire and in the recording (`Claim`, `LetGo`, `PingLane`), and the intake turns them into `SmithOrders`. Besides what it owns it changes a line or two in `CommandRejection.cs`, `TickData.cs`, `Ramparts.cs`, `SmithStage.cs`, `SmithInputs.cs`, `HeroState.cs`, `Stages.cs` and `EconomyStage.cs`, takes a skill that waited away in `OwnHero.cs` when the server has read F, and the tests that pin those.

**Done when:**
1. Claim, let go and the lane ping go from a client to `SmithOrders`; a lane that does not exist is refused. → `ServerSmithTests.Claims_travel`
2. Both teams get his strikes, seals, claim and return, and nothing that only one team may see. → `ServerSmithTests.Both_teams_see_the_same`
3. A match with claims plays back the same from its recording. → `ReplayTests.Claims_are_recorded`
4. F pressed in the last four ticks before he kneels is kept, as every other button (R121). An older press is not, and the client does not ask again (R27). → `SmithClientTests.Held_early_counts`
5. The news name who took a hero down. → `ServerNewsTests.The_taker_has_a_name`
6. Who is not there claims nothing: when his connection is gone, or silent for half a second, the server lets go of F for him, and others can claim. → `LostClaimTests.Nobody_claims_who_is_not_there`

**Must-hold:** 1, 2, 3
