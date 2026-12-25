## T-132 The real Steam connection

**User:** My friends join me through Steam, without addresses or open ports.

**Lane:** parallel

**Machine:** pc

**Spec:** 21, 24, `docs/design/SERVICE.md`

**Owns:** `Game/Packages/com.relay.steam/**`, `Server/Relay.Steam/**`, `Tests/Relay.Steam.Tests/**`

**Stays out of:** rules, Valve's files in the repo

**Blocked by:** T-106, T-115

**Good to know:** SDK 1.65 is in Michael's Downloads, he accepted the agreement on 23 December. Its files stay on his PC and never go into the repo.

**Done when:**
1. Identity by Steam's ticket, checked by the service. → `SteamIdentityTests`
2. A match over Steam's network between two processes. → the pull request

**Must-hold:** none
