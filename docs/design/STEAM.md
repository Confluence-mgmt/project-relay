# Steam: who somebody is, and the way into a match

T-132. Friends join through Steam, without addresses and open ports. [Decision 0003](../decisions/0003-steam-networking.md) says why this library, [SERVICE.md](SERVICE.md) what the room service does.

## The plan

| Part | What it does | Where |
|---|---|---|
| `SteamChannel`, `SteamListener` | An `IChannel` over Steam's network, so match and client notice no difference | `Game/Packages/com.relay.steam` |
| `SteamProof` | Gets a ticket from the Steam program of the player and makes the proof for `RoomClient` of it | the same |
| `SteamIdentity` | An `IIdentityCheck` for the room service: is the ticket real, for our game, new, and his? | `Server/Relay.Steam` |
| `SteamApi`, `SteamServerApi`, `SteamUserApi` | The only files that know the wrapper Steamworks.NET. Everything above talks to three small interfaces | `Server/Relay.Steam` |
| `SteamDoor` | An `IMatchDoor`: the players come to the match server over Steam (T-146) | `Server/Relay.Steam` |
| `relay-steam serve` | The room service with Steam. Without Steam there is `Relay.Service`, as before | `Server/Relay.Steam` |
| `relay-steam try` | On Michael's PC: identity, a room, a match over Steam between processes, the result, with Valve's test game 480 | `Server/Relay.Steam` |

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

## How friends meet (T-146)

1. The game signs in with a Steam ticket. The service remembers the Steam number of the session.
2. Room, picks and loading as always. For each match the service starts its own program with the word `match`. That one logs on to Steam by itself, gets a number of its own, and only then says `Ready` with it.
3. `connect` answers with `steam:<number>` as the host. In the game that is `MatchSeat.SteamId`, and the way in is `SteamHub.Connect(seat.SteamId, seat.Port)`.
4. The match server lets only accounts near that have a seat here. Then the gate compares: a token opens its seat only for the account that it was made for. Somebody else's token opens nothing and is not used up by it.
5. Lost line: ask for a new token and connect again, as without Steam.

Steam numbers go to the match server and into no log of the service. No player is told the number of another one.

**What still keeps friends apart:** the rooms are plain HTTP and answer on their own machine only. For the match nobody needs an address, but the game has to find the *service*. That is the rented server of [HOSTING.md](HOSTING.md) with a
certificate, and its fixed address built into the game. Nobody types it.

## What Unity needs on the PC

Nothing of this is done yet. It is one ticket for the PC.

1. **The wrapper as a package.** In `Game/Packages/manifest.json`:
   `"com.rlabrecque.steamworks.net": "https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#ea51b029"`. This is version 2025.165.0 for SDK 1.65 (decision 0003). It brings Valve's libraries along, and Unity puts them
   into `Game/Library`, which git ignores. Never copy the package into `Game/Packages`, that folder is public.
2. **An assembly of its own**, for example `Game/Assets/Relay/Steam/Relay.Game.Steam.asmdef`. References: `Relay.Steam`, `Relay.Client`, `Relay.Client.Rooms`, `Relay.Protocol`, `com.rlabrecque.steamworks.net`. "Allow unsafe code" on.
   Only for Windows, Linux and the editor.
3. **Two files into it:** `SteamApi.cs` and `SteamUserApi.cs` from `Server/Relay.Steam`. They are written for it: they compile as C# 9 for .NET Standard 2.1 (tried here, with the wrapper but without Unity). Better than a copy: move them into
   this assembly and let `Relay.Steam.Server` compile them from there.
4. **The app number.** While developing a file `steam_appid.txt` with `480` in the folder of the project and beside the built game, not in the repo. In a build that Steam starts it is not needed.
5. **Once at the start:** make one `SteamUserApi`, one `SteamProof` and one `SteamHub` of it. If that throws `SteamMissingException`, say "Start Steam first" and stop there. Every frame `SteamProof.Update`, also in the menu. At the end `Dispose`, or the
   editor keeps Steam open.
6. **Into the room:** `new RoomClient(address, proof.GetAsync)`. **Into the match:** `new MatchClient(hub.Connect(seat.SteamId, seat.Port), seat.MatchId, seat.Seat, seat.Token, rules)`. When `seat.SteamId` is 0 it is a match on this machine, as today.
7. **To check there:** the trial script first, because it needs no Unity. Then two PCs with two accounts. With one account only one player can be in a match.

Later: our own app number ($100, decision 0003), and "Join" in Steam's friends list. With it nobody even types the code.
