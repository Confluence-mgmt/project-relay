## T-097 Bots a person can beat

**User:** My first match is winnable, and I can choose a harder one when I am ready.

**Lane:** serial

**Machine:** cloud

**Spec:** 23, RULINGS R96, R110

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Bots/**`, `Tests/Relay.Sim.Tests/Bots/**`

**Stays out of:** Rules, heroes, protocol, Unity

**Blocked by:** T-092

**Good to know:** Michael knows League and did not kill the regular bot once in his first match. Regular was thought to be "about what most people can do" and is not: it aims within 8 degrees, reacts in 0.4 s, never forgets a cooldown. Research how League, Dota and Heroes of the Storm make weak bots that still feel like players: they hesitate, miss, greed, forget, step too far. Weak must not mean stupid. T-071 compares rule sets with regular and strong, so say what a change does to its numbers.

**Done when:**
1. Three levels with a written picture of the person each one stands for. Beginner loses clearly to a simple steady player that is written as a test. → `BotLevelTests.Beginner_can_be_beaten`
2. Beginner makes visible, human mistakes, never standing still or walking into walls. → `BotLevelTests.Mistakes_like_a_person`
3. Neighbouring levels are clearly apart: the better one wins 75 to 90 in 100. → `BotLevelTests.Steps`
4. The playtest of T-098 agrees that beginner is beatable. Michael judges it in the next big test. → `BotLevelTests`

**Must-hold:** none
