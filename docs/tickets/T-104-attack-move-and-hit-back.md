## T-104 Attack-move, and heroes that hit back

**User:** I press A and click, and my hero fights his way there. When I stand still beside an enemy, he defends himself.

**Lane:** serial

**Machine:** cloud

**Spec:** 04, 16, RULINGS R16, `docs/design/PLAYTEST.md`

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Intake/**`, `Game/Packages/com.relay.core/Runtime/Sim/Movement/**`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Game/Packages/com.relay.protocol/Runtime/Protocol/**`, `Game/Assets/Relay/Runtime/Duel/DuelInput.cs`

**Stays out of:** Smith, bots, heroes

**Blocked by:** T-070, T-103, T-111, T-112, T-119, T-123, T-131

**Good to know:** SPEC 04 promises attack-move on A and it does not exist. A hero without an order never hits back, League's do. Take League's rules: attack-move goes to the click and attacks what comes into range, choosing the nearest to the cursor at the click, a setting for quick attack-move, auto-attack for idle heroes with an off switch, minions and towers never pulled by accident.

**Done when:**
1. A and a click. → `OrderTests.Attack_move`
2. Idle beside an enemy he attacks, Stop stops it, Hold holds his place. → `OrderTests.Idle_hits_back`
3. Predicted by the client, sent in the protocol, on the key in the window. → `PredictionTests`, `DuelInput` test
4. Playtest again: nothing got worse.

**Must-hold:** none
