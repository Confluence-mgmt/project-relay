# Steam: who somebody is, and the way into a match

T-132. Friends join through Steam, without addresses and open ports. [Decision 0003](../decisions/0003-steam-networking.md) says why this library, [SERVICE.md](SERVICE.md) what the room service does.

## The plan

| Part | What it does | Where |
|---|---|---|
| `SteamChannel`, `SteamListener` | An `IChannel` over Steam's network, so match and client notice no difference | `Game/Packages/com.relay.steam` |
| `SteamProof` | Gets a ticket from the Steam program of the player and makes the proof for `RoomClient` of it | the same |
| `SteamIdentity` | An `IIdentityCheck` for the room service: is the ticket real, for our game, new, and his? | `Server/Relay.Steam` |
| `SteamServerApi`, `SteamUserApi` | The only two files that know the wrapper Steamworks.NET. Everything above talks to three small interfaces | `Server/Relay.Steam` |
| `relay-steam try` | On Michael's PC: identity, and a match between two processes, with Valve's test game 480 | `Server/Relay.Steam` |

**How it goes.** The match server logs on to Steam without an account and gets a Steam number of its own. It listens there, under no address. The service tells the client that number with the seat token. The client connects to the number,
and Steam finds the way, through its relays if need be. Both sides are known to each other by certificate: the client reaches exactly this server, and the server knows the Steam number of the player before his first message.

**Identity without a key.** A game server may check a ticket with Steam by itself (`BeginAuthSession`). For that nobody needs a publisher key, so it can be tried today. Tickets work once. The name is what the player says of
himself, and proves nothing.

**What that does not close.** Such a ticket is for our game, but not for *our server*: the player cannot name the server before he is signed in, because it gets a new Steam number at each start. So whoever tricks a player into connecting to a
false server of the same game can take his ticket and sign in here as him, once and within a minute. Among friends that is acceptable. **Before strangers play, the way with the publisher key has to be in**: there the ticket names our service.

**With a publisher key, later.** SPEC 39 wants the other way: the client asks for a ticket "for the web", and the service asks Valve's web address with our key. It also says whether he owns the Playtest. Only `ISteamTickets` changes for it.
The key then lives in the safe of the host, never in the repo, a log or a chat. Not written yet, because nobody could try it.

## Nothing of Valve's in here

- The repo has our code only. **Steamworks.NET** is MIT ([nuget](https://www.nuget.org/packages/Steamworks.NET)).
- **Two versions of it, on purpose.** Here and on GitHub 2024.8.0, which holds no file of Valve's (its table of contents was read before it was fetched). It is for SDK 1.60, and its networking interface is 012. SDK 1.65 has 013, so on the PC the
  build takes [Steamworks.NET.AnyCPU](https://www.nuget.org/packages/Steamworks.NET.AnyCPU/2026.165.3) 2026.165.3, also MIT, for 1.65. That package does carry Valve's library. So it is never fetched here, only on the PC on which the agreement was accepted.
- `steam_api64.dll` comes from the SDK in Michael's Downloads. The script takes this one file out of it and puts it outside the repo. A build without it works, and starts with a clear sentence and no Steam.

## What is still missing for friends to play

A ticket of its own, because it changes the service: `Ready` has to carry the Steam number, `connect` has to hand it out, the match process has to listen with `SteamListener` when it has Steam, and the gate has to compare the Steam number
with the seat. Unity needs the wrapper as a package on the PC. And our own app number, which costs $100 (decision 0003).
