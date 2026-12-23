## T-115 A server in a box

**User:** Six friends far from Michael's PC play on a server that is near them and never stutters.

**Lane:** parallel

**Machine:** cloud

**Spec:** 20, 22, 26, 34, `docs/design/SERVICE.md`, `docs/design/PING.md`

**Owns:** `deploy/**`, `docs/design/HOSTING.md`, `Tools/Relay.Load/**`, `Tests/Relay.Load.Tests/**`

**Stays out of:** Renting, accounts, anything public or paid, the service's code

**Blocked by:** none

**Good to know:** nothing is hosted in this ticket. It answers what a match costs a machine, packs the server so that any Linux host can run it, and puts a choice with prices before Michael. Prices come from a web search and carry their date. First players are in South America and maybe beyond: ping matters more than price.

**Done when:**
1. Load: whole matches with six clients, how many at once on one core before a tick is late, memory and bytes per second for each player. → `LoadTests`, `docs/design/HOSTING.md`
2. An image without a root user, with a health check, a clean end that lets matches finish, logs without secrets, built and started on GitHub's machine. → a run linked in the pull request
3. HOSTING.md begins with a page for Michael: three choices with monthly price, ping to La Paz and other likely places, what he must do himself, my recommendation.
4. What an update does to matches that are running. → HOSTING.md

**Must-hold:** none
