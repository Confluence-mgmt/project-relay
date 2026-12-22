## T-029 Send each player only what they may see

**User:** A hacked client cannot reveal hidden enemies.

**Lane:** serial

**Machine:** cloud

**Spec:** 06, 21, 24 (recovery), 39 (baselines and deltas)

**Owns:** `Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/**`, `Tests/Relay.Protocol.Tests/Messages/**`, `Server/Relay.Server/**`, `Tests/Relay.Server.Tests/**`, `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Client.Tests/**`, `Tools/Relay.Tools/Duel/**`, `Tests/Relay.Tools.Tests/Duel/**`

**Stays out of:** Sim, prediction (T-030). In Client only what reading the new messages needs

**Blocked by:** T-012, T-021, T-028, T-032, T-037, T-041

**Good to know:** `TeamSees` is for enemies and neutrals. A team is always sent its own units without asking it. From T-041: walls and brush are at `host.Map?.Map.Sight`. `DuelBot` in Tools picks its target from the snapshots, even through walls, and must cope with an enemy it cannot see.

**Done when:**
1. A hidden enemy's position, action and hits never appear in any packet to the other team. Checked on the raw bytes of 10,000 random ticks. → `VisibilityTests.Hidden_heroes_are_not_sent`
2. Your own cooldowns, charges, shields and buffs are sent to you, and enemy cooldowns to nobody. → `VisibilityTests.Own_state_only`
3. Deltas build on an acknowledged full snapshot. A lost one leads to a new full snapshot. → `DeltaTests.Recovers_from_a_lost_baseline`
4. A player who rejoins gets a correct filtered picture. → `VisibilityTests.Rejoin_shows_only_what_is_visible`

**Must-hold:** 3
