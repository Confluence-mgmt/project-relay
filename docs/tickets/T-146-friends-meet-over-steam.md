## T-146 Friends meet and play over Steam

**User:** I start the game from Steam, my friend joins my room, and we play. Nobody types an address.

**Lane:** serial

**Machine:** cloud

**Spec:** 20, 24, 26, 39, `docs/design/STEAM.md`, `docs/design/SERVICE.md`

**Owns:** how the room service, the match server and its gate use `Game/Packages/com.relay.steam/**` and `Server/Relay.Steam/**`, and their tests

**Stays out of:** Steam's website, money, keys, the look of the rooms (T-125)

**Blocked by:** T-132, T-143

**Good to know:** T-132 has the channel and the identity. Missing: the service passes on the server's Steam number, the match process listens over Steam, the gate compares Steam number and seat. Without Steam everything works as today, for tests and for us. Nothing of Valve's goes into the repo.

**Done when:**
1. With a pretended Steam: sign in, room, match, result, rejoin after a lost line, all without an address. → `SteamRoomTests`
2. A person with a right ticket but another's seat stays outside. → `SteamRoomTests.Another_ones_seat`
3. A list of what the Unity package needs on the PC. → `docs/design/STEAM.md`

**Must-hold:** 2
