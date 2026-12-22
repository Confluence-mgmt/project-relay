## T-065 What the first matrix found

**User:** Dashes go past people, a charge can be seen coming, a perfect block pays off, and a button pressed a moment early is never eaten.

**Lane:** serial

**Machine:** cloud

**Spec:** 04, 10, 12, 14, 38, RULINGS R38, R66, R67, R69 to R73, `docs/design/MATRIX.md`

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Movement/**`, `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/AbilityDef.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/**`, `Tests/Relay.Sim.Tests/Casting/**`, `Tests/Relay.Sim.Tests/Movement/**`, `Tests/Relay.Sim.Tests/Heroes/**`, `Tools/Relay.Tools/Matrix/**`, `Tests/Relay.Tools.Tests/Matrix/**`, `docs/design/MATRIX.md`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs`, `Game/Packages/com.relay.core/Runtime/Sim/World/CastState.cs`, `Game/Packages/com.relay.core/Runtime/Sim/World/TickData.cs`, `Game/Packages/com.relay.core/Runtime/Sim/World/Stages.cs`, `Tests/Relay.Sim.Tests/World/TestWorlds.cs`, `Tests/Relay.Tools.Tests/Duel/DuelReportTests.cs`, `Tests/Relay.Tools.Tests/ReplayPage/ReplayPageTests.cs`, `Tests/Relay.Server.Tests/VisibilityTests.cs`

**Stays out of:** Damage numbers, skill trees, protocol, server, Unity

**Blocked by:** T-060, T-063

**Good to know:** two more files belong to it that are inside what T-072 owns, agreed with the coordinator: `OwnHero.cs` of the client and `NewCastRulesTests.cs`. T-072 merges after this one. the scenes with ticks and places are in `docs/design/MATRIX.md`. T-030's client predicts with the same rules. T-064 (Kite) waits for this one before it merges.

**Done when:**
1. A dash without a hit goes its full way through heroes and separates only at its end, never into a wall and never pushing someone under a gate. → `DashTests.Passes_through`
2. Dragon Kick's slide stops at a body and pushes nobody. → `JinwooTests.Slide_stops_at_a_body`
3. Shoulder shows itself for 3 ticks before it moves, and its 5 ticks of recovery count from the contact. → `BraumTests.Shoulder`
4. After a perfect block Braum may act at once, and the weaker damage from the front stays until he does. → `BraumTests.A_perfect_block_frees_him`
5. A button pressed in the last four ticks of a stun or root comes out after it. → `KeptCastTests.Kept_through_a_stun`
6. The matrix runs again, and every changed pair has a new verdict. → `MatrixTests.Nothing_changed_silently`

**Must-hold:** 2
