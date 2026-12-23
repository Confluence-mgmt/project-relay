## T-120 A bot between beginner and regular

**User:** When beginners get easy, the next bot is a fair fight and not a wall.

**Lane:** parallel

**Machine:** cloud

**Spec:** 18, RULINGS R110

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Bots/**`, `Tests/Relay.Sim.Tests/Bots/**`

**Stays out of:** rules, client, server

**Blocked by:** T-097, T-086, T-112, T-124, T-131

**Good to know:** three average people win 73% against beginners and 2% against regular.

**Done when:**
1. Average people win 40 to 60 of 100 against it, on at least 120 seeds never used for tuning. → `docs/design/BOTS.md`
2. It beats beginner and loses to regular. → `BotLevelTests.Every_step_holds`

**Must-hold:** 1
