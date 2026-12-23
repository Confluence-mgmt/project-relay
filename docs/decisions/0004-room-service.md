# 0004: How does the game talk to the room service, and the service to its matches?

**Status:** accepted, 23 December 2026 (T-100)

## The question

SPEC 39 wants rooms, sign-in and results from one control service, apart from the match. Which transport does the window in Unity use for that, now on this machine and later with
Steam over the internet? And how does the service talk to the match servers that it starts?

## Options, for the game and the service

Marks: **S** a source says so, **I** our inference, **T** tested here.

| | HTTP with a held-open question | WebSockets | Our own datagrams |
|---|---|---|---|
| What it is | JSON over HTTP by Kestrel, which .NET ships. "Tell me when it is different from what I have, or after 20 seconds" | One open connection, both sides send | The messages of the match also for rooms |
| Speed | **T** news arrive as soon as the room changes | the same | the same |
| Who already solved the hard parts | TLS, limits on size, time and number, rate limits [1], status codes, proxies | TLS yes. Rates, acknowledgement, order after a reconnect and the size of a message are ours | Nobody |
| Unity on Windows | **I** Unity's own `UnityWebRequest`, or `HttpClient` | **I** `ClientWebSocket` works, but threads, reconnect and pings are ours | Works already |
| Steam later | **S** the ticket goes to our server, and our server asks Valve over HTTPS [2]. Our side is one POST | The same POST is needed before the socket | Steam's network could carry it, but Valve's check is HTTPS all the same |
| What can go wrong | One connection for each waiting player | A lost connection has to be repaired by our own rules | A login over an unencrypted protocol of our own |

## The choice

**HTTP with JSON, and a held-open GET for news.** SPEC 39 describes HTTP operations already, and T-094 made every press repeatable by its ID, so a lost answer is just asked again. That is
the hard part of a socket, and we need none of it. A room changes a few times a minute. The match keeps its own network, where every millisecond counts.

- The question for news uses two standard headers and nothing of our own: `If-None-Match` with the tag of what the client has, and `Prefer: wait=20` [3]. A client that knows neither still works, it just asks more often.
- **One match, one process**, as SPEC 22 says. Service and match server talk in lines of JSON over the **input and output pipes** of the child. The system gives those to parent and
  child and to nobody else, so there is no port to attack, no password to leak, and when the service dies each match server sees its pipe close and ends.
- **Seat tokens are random, and only their hash travels to the match server.** No signature and so no key that could be stolen. A match server crosses a token off when it is used.
- Plain HTTP and **this machine only**. There is no option to listen anywhere else. That comes together with certificates and real identities.

## What would change it

- Match servers on another machine than the service: then the pipes become a connection with TLS and credentials of its own. `IMatchServers` is the only place that knows.
- Chat, or anything that changes many times a second: then a WebSocket beside this, for that alone.
- More players waiting than one process holds open. We have not measured how many that is.

## Sources

[1] [Rate limiting in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit), which also warns of one limiter for each address that a stranger makes up ·
[2] [Steam, user authentication](https://partner.steamgames.com/doc/features/auth) · [3] [RFC 7240](https://www.rfc-editor.org/rfc/rfc7240). Read 23 December 2026.
