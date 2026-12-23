## T-118 Specs as plain rules

**User:** My spec changes how I fight, and does exactly what its card said.

**Lane:** parallel

**Machine:** cloud

**Spec:** 08, 11 to 15, `docs/design/TREES.md`, RULINGS R29, R105, R106

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Specs/**`, `Tests/Relay.Sim.Tests/Specs/**`, and once the numbers in `Sim/Stats/StatTable.cs`

**Stays out of:** Combat, casting, heroes, protocol. Nothing is connected yet

**Blocked by:** T-095, T-109

**Good to know:** the third foundation after stats (T-102) and items (T-109), built the same way. The review of T-109 found twice that the order inside one tick decided something: here from the start it must not.

**Done when:**
1. Two specs and their upgrades for all six heroes as data, stats through the sheet of T-102. → `SpecTableTests`
2. Choosing: when, secret, revealed, nobody chose, dead, reconnect. → `SpecChoiceTests`
3. Every rule at a named moment: stacks, Rage, taunt, sting, Killing Blow, Hunter's heads with cap and death. → `SpecRuleTests`
4. The order inside a tick never matters. → `SpecRuleTests.Any_order`
5. A list for the connecting ticket. → the pull request

**Must-hold:** none
