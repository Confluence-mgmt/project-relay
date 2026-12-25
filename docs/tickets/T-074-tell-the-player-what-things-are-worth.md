## T-074 Tell the player what things are worth

**User:** I see who is worth hunting, how far a gate is from its next piece, when a camp loses patience, and how long our Forged Guard lasts.

**Lane:** serial

**Machine:** pc

**Spec:** 04, 08 to 10, 20, `docs/design/PACE.md` (ticket E), RULINGS R80, R83, R84, R88, R89

**Owns:** `Game/Packages/com.relay.protocol/**`, `Server/Relay.Server/**`, `Game/Assets/Relay/**`, `Tests/Relay.Protocol.Tests/**`, `Tests/Relay.Server.Tests/**`, `Tests/Unity/**`

**Stays out of:** Sim

**Blocked by:** T-070, T-088, T-091, T-099, T-104, T-112, T-113, T-114, T-117, T-119, T-121, T-123, T-125, T-128, T-129, T-131, T-133, T-134, T-147, T-148, T-150

**Good to know:** everything new on the wire goes through the hacker probe. The bounty is shown as League shows it (R88), as long as it betrays nothing.

**Done when:**
1. The bounty betrays nothing hidden. → `HackerProbeTests.The_bounty`
2. Gate marks at 75, 50 and 25%, gold that jumps when one is reached, camp ring and its patience, tells of bite and bolt, 60 s on the guard button, rams on the pit timer. → `MatchScreenTests.What_things_are_worth`

**Must-hold:** 1
