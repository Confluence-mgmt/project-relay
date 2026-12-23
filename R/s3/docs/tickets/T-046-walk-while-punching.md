## T-046 Jinwoo walks while he punches

**User:** Press Q and keep moving. The punches go on, and you can stay on someone who walks away.

**Lane:** serial

**Machine:** cloud

**Spec:** 12, 13 (reference fight), RULINGS R33

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Heroes/**`, `Game/Packages/com.relay.core/Runtime/Sim/Casting/**`, `Game/Packages/com.relay.core/Runtime/Sim/Movement/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/AbilityDef.cs`, `Game/Packages/com.relay.core/Runtime/Sim/World/HeroState.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, `Tests/Relay.Sim.Tests/Heroes/**`, `Tests/Relay.Sim.Tests/Casting/**`, `Tests/Relay.Sim.Tests/Movement/**`

**Stays out of:** Navigation, map, protocol, server, Unity

**Blocked by:** T-042

**Good to know:** Michael played it and said Q locks him in place, which is not what he wants. Make "may walk while casting" a setting of each ability, off for W, E and R, so that other heroes can use it. The speed while casting is a number too (100% here). Look at how other MOBAs handle moving during a multi-hit cone.

**Done when:**
1. A move order given before or during Q moves Jinwoo at normal speed on every tick of it. → `WalkingCastTests.Moves_during_q`
2. The five hits come on the same ticks as today, from where he stands at each hit, in the direction locked at the press. → `WalkingCastTests.Hits_from_where_he_stands`
3. With an attack order he follows a target who walks away and still hits it. → `WalkingCastTests.Stays_on_a_fleeing_target`
4. Stun and root still stop his walking, a stun before the last hit still ends Q, and W, E and R still hold him. → `WalkingCastTests.Everything_else_holds`
5. The reference fight of section 13 gives the same numbers. → existing `JinwooTests`

**Must-hold:** 2
