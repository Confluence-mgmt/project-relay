## T-074 Tell the player what things are worth

**User:** I see who is worth hunting, how far a gate is from its next piece, when a camp loses patience, and how long our Forged Guard lasts.

**Lane:** serial

**Machine:** pc

**Spec:** 04, 08 to 10, 20, `docs/design/PACE.md` (ticket E), RULINGS R79, R80, R83 to R85

**Owns:** `Game/Packages/com.relay.protocol/**`, `Server/Relay.Server/**`, `Game/Assets/Relay/**`, `Tests/Relay.Protocol.Tests/**`, `Tests/Relay.Server.Tests/**`, `Tests/Unity/**`

**Stays out of:** Sim

**Blocked by:** T-067, T-068, T-070, T-073

**Good to know:** everything new on the wire goes through the hacker probe. The price is a sign in three steps, renewed every 30 s (R85).

**Done when:**
1. The price sign betrays nothing hidden between two renewals. → `HackerProbeTests.The_price_sign`
2. Gate marks at 75, 50 and 25%, gold that jumps when one is reached, camp ring and its patience, tells of bite and bolt, 60 s on the guard button, rams on the pit timer. → `MatchScreenTests.What_things_are_worth`

**Must-hold:** 1
