## T-019 Prove Steam networking on a plain server

**User:** We know early whether players can connect through Steam to our own server program.

**Lane:** parallel

**Machine:** cloud

**Spec:** 34 (networking decision), 39, 40, decision 0001. Valve's and Steamworks.NET's own documentation

**Owns:** `Tools/SteamProbe/**`, `docs/decisions/0003-steam-networking.md`

**Stays out of:** Relay.slnx, every other project. The probe is not part of the shipped code

**Blocked by:** none

**Done when:**
1. A small separate .NET 10 program loads the native Steam game server library on Linux x64, or the exact reason it cannot is written down with the output.
2. Two processes on one machine open a connection with CreateListenSocketIP and ConnectByIPAddress and exchange 1,000 messages on the reliable and unreliable lanes, or the exact blocker is shown. → `SteamProbe` exit code 0
3. The decision record says what works without a partner account, what needs one, what authentication and encryption the connection has, which binding and version to use, and what its licence allows in a public repo. Each point has a source.
4. No Valve SDK file, key or account detail is committed. Files are fetched at a pinned version with a checksum, only if their terms allow it. Anything that needs a login, an agreement or a payment stops there and goes in the record as Michael's step.
5. It recommends keep, change or wait for decision 0001.

**Must-hold:** 4, 5
