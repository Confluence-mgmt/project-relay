## T-069 The Smith in a real match

**User:** The Smith comes, strikes five times, kneels when we block twice, and sends us more rams each visit.

**Lane:** serial

**Machine:** cloud

**Spec:** 10, 32, 38, `docs/design/PACE.md` (The Smith), RULINGS R26 to R28, R84, R87

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Smith/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/**`, `Game/Packages/com.relay.core/Runtime/Sim/World/**`, `Game/Packages/com.relay.core/Runtime/Sim/Combat/**`, `Tests/Relay.Sim.Tests/Smith/**`

**Stays out of:** The Forged Guard (T-070), protocol, server, Unity

**Blocked by:** T-066, T-076, T-079, T-080, T-081, T-083, T-090

**Good to know:** `docs/UNITS.md` has his id and his places in the tick order. The notes from T-038 in `docs/ROADMAP.md` say what whoever connects him must do.

**Done when:**
1. Five strikes 8 s apart, 44 s, two blocks bring him down, one is not enough. → `SmithAliveTests.Five_strikes_two_blocks`
2. 1, 2, 3 and 4 rams by visit, in the next wave of the chosen lane. → `SmithAliveTests.Rams_by_visit`
3. Everyone sees the line, the seals and the claim. → `SmithAliveTests.Nothing_hidden`
4. Claims on one tick favour no colour. → `SmithAliveTests.Fair_claims`

**Must-hold:** 2
