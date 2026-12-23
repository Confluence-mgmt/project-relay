# The room service

T-100. One plain .NET process in `Server/Relay.Service`: who is signed in, the rooms of `Server/Relay.Rooms` ([ROOMS.md](ROOMS.md)), a match server for each match, and the results. Everything is in
memory, a restart forgets it (T-101 stores results). Why HTTP: [decision 0004](../decisions/0004-room-service.md).

    dotnet run --project Server/Relay.Service -- --identity stand-in        # http://127.0.0.1:47700, this machine only

A release build has no stand-in and does not start with it. `scripts/check.sh` proves that.

## For the client

All bodies are JSON with names in `camelCase` and at most 2 KB. What is not in this table is refused with 400. Numbers of matches are text, because they have 20 digits.
After the sign-in every request has `Authorization: Bearer <session>`.

| Request | Body | Answer |
|---|---|---|
| `POST /v1/sessions` | `proof`, `protocol`, `build`, `rules` | `session`, `idleMs`, `longestMs`. 401 `WrongProof`, 409 `WrongVersion`, 429 `TooManyFromHere` |
| `POST /v1/rooms` | `id` | A room with me as its leader. 503 `TooManyRooms` or `ServiceIsEnding` |
| `POST /v1/rooms/join` | `id`, `code` | The room, also to come back into a match |
| `POST /v1/room/action` | `id`, `expects`, `action`, and `seat`, `hero`, `guest` or `order` | The room afterwards. 503 `ServiceIsEnding` for `StartCheck` |
| `GET /v1/room` | | The room now |
| `POST /v1/matches/{id}/connect` | | `outcome` `Done`: `host`, `port`, `seat`, `token`, `lifeMs`. `Starting`: ask again in half a second. `NoSuchMatch` |
| `GET /v1/matches/{id}/result` | | `outcome` `BlueWins`, `RedWins`, `Draw` or `Void`, or null while it runs. 404 for whoever did not play in it, and for one that was never started |

- **Everything about rooms has the same answer:** `outcome`, `room`, `goodbye`, `names`, `nowMs`, `isEnding`. Times in the room are on the clock of `nowMs`.
- **`id`** is a new GUID for each press. No answer came? Send the same again. It is one press.
- **News:** send the `ETag` of the last answer as `If-None-Match`, and `Prefer: wait=20`. The answer comes when something has changed, or 304 after 20 seconds. Then ask again at once. This is also how the service
  knows that somebody is there. One question at a time for each player: a second one ends the first.
- **Into the match:** when `room.matchId` is there, ask for `connect` until it is `Done`, load, then join with the token as the bytes that its hexadecimal text stands for. The room counts a player as loaded while he has his seat, so ask
  for the token when everything is loaded, and stay: the match begins when all are there at the same moment. Whoever is gone before that is one of those the others wait for. Lost connection: ask for a new one, at any time until the end. It ends the connection before.
- **401** at any time: sign in again. The same person is the same player and still in his room. **429**: wait a second.

## What a match server does

`Relay.Service match` is started by the service and hears what to play as its first line. It says `Ready` with its port, `Beat` every second, `Seated` for each connection that takes a seat, `Unseated`, `Started`, and once `Ended`.
In front of the match is a gate: it takes the first message of each connection, checks the token, and tells the match the seat and the name that the *service* has given. What the client says of itself does not count.
Whoever has no token never gets to the match, so a crowd cannot fill it. Of those who say nothing the gate keeps 256, the newest, for 5 seconds.
The service never waits for a match server: what it has to say goes into a queue for each of them, and there is one open ticket for a seat at a time.

| When | Then |
|---|---|
| Does not start, not ready within 30 s, ends without a result, 30 s without a line, a result that makes no sense | Void. Everyone is back in the open room and told so. The process is killed |
| Not begun 60 s after the picks | The room is open again and names who is missing. The process is killed |
| 15 s without a line | A line in the log |
| A second result | The first one stays. If they differ it is an INCIDENT in the log |
| Anything after void | Not heard |
| Someone leaves while it loads | The room is open again, the match server is killed |
| 15 s after the result it is still there | Killed |
| The service is told to end (`SIGTERM`, Ctrl+C) | No new rooms and matches. Who picks is back in the open room, and `isEnding` says why. What is played or loads goes on. 20 s after the last result the service ends, or at once when nothing is played and nothing has ended just before. Match servers do not listen to these signals themselves, because a terminal sends them to all at once. A second signal: at once, and what is played is void |
| The service is gone | The match server sees its pipe close and ends |
| No place: eight run already, or four from its address | Not started, and the room is open again. A match that everybody has left, or in which nobody has had his seat for 20 s, ends early if that makes the place |
| One of its players has broken off or started eight within 5 minutes | Not started. A start counts for whoever broke it off, and if nobody did, for the leader |

## What keeps strangers out

- Sessions and tokens are 32 random bytes. The service keeps only their hashes, and neither they nor room codes nor names of the platform are written into the log. A test reads the whole log for them.
- A session ends after half an hour without a request, after 12 hours, and when the same person signs in again.
- **Limits.** For each player 15 requests a second, 40 at once. Without a session 5 a second for each address, 30 at once. Signing in has its own count. 64 connections for each address: the
  newest one is dropped. 32 sessions for each address: one more only takes the place of one that is in no room and was not used for 40 seconds, and if there is none it is refused with 429. Whoever signs in again keeps his place.
  Half a request is cut off after 5 seconds, a match writes at most a line a second into the log after its first 40.
- **One address, many people.** Somebody behind the same address can keep *new* people from signing in, and use up its places for matches. He cannot throw anybody out who is there. That is the price of counting by address, and
  goes away when the count goes by Steam account.
- Web pages cannot reach it through somebody's browser: another host name is refused, and so is a body that is not JSON.
- Names of players come from the identity, cleaned as everywhere (`PlayerName`).

## Before it may leave this machine

Certificates. Steam instead of the stand-in. Addresses behind a proxy, and IPv6 counted by network and not by address. Results in a database (T-101). Match servers over Steam's network
(decision 0003). Somebody who reads the INCIDENT lines. The limits above are guesses until a real group has played.
