# Where our matches run

T-115, 23 December 2026. Nothing is rented, hosted or registered. The load was measured on GitHub's machines. Prices and pings
were looked up on 23 December 2026 and carry their source. What is still marked `OPEN` nobody has read yet.

## For Michael

**A small machine is plenty.** One whole match with six players needs under 2% of one processor core and 150 to 210 MB of memory. A machine with 2 cores and 4 GB runs the 8 matches at once
that we allow today, which is 48 people, and is mostly idle. So we do not pay for power, we choose by **ping**: how near the machine is to the players.

**You do not need to do anything yet.** Until Steam is in, the server only talks to its own machine, on purpose. The box is packed and tested, so that the day after Steam works it can move.

| | A. A small rented server in South America | B. A big cloud, by the hour | C. The PC of one of you |
|---|---|---|---|
| What it is | One Linux machine with a fixed monthly price | The same machine at a company like Amazon, switched on for test evenings | The server runs beside the game, the friends come in through Steam |
| Price a month | **About $20 in Santiago**, $30 in São Paulo, 3 TB of data included ([Santiago](https://easypanel.io/server-finder/plans/vultr/vc2-2c-4gb), [São Paulo](https://space-node.net/blog/vultr-vps-review-2026); Vultr's price list as others read it, before tax). A core of its own is about twice that | `OPEN`, and data costs extra ([machines in São Paulo](https://aws-pricing.com/sa-east-1.html), [data](https://cloud-credits.org/prices/data-transfer/sa-east-1)) | Nothing |
| Ping from La Paz | **Santiago 46 ms**, São Paulo 62 ms (measured between data centres, [19 November](https://wondernetwork.com/pings/Santiago) and [1 December](https://wondernetwork.com/pings/Sao%20Paulo); a home line adds to it) | The same city, about the same ping | Very good for whoever is near, bad for the others. And whoever hosts has none at all, which is unfair |
| Always there | Yes | Only when switched on | Only when that PC is on. When it stutters, six people stutter |
| What you must do | Open an account, add a card, say which city. 15 minutes. The rest is ours | The same, and set a limit for the bill. That is the part where people get surprised | Leave the PC on |

**My recommendation: A.** One small server with a fixed price, by the month, cancelled any time. No surprise on the bill, and it is there when somebody wants to play at midnight.
B only if A has no city with a good ping. C is right for a first evening with friends, not for a fair test.

**Which city?** For La Paz it is Santiago so far: nearer in time and a third cheaper than São Paulo. But the other testers count too. Before we rent, each of your testers runs one test page that measures the ping to both, and the
city wins in which the *worst* ping of the group is lowest ([PING.md](PING.md): up to 80 ms is tuned, up to 140 playable). If some of them are in North America or Europe, no single city is good for all, and then we
play in the one of the bigger group.

## What a match costs a machine

`relay-load` plays whole matches as they are: each server is a process of its own with the host, the clock and the loop of the real one, and six players each connect over the network. They click three to
five times a second, use every button, fight, run and die. All servers share **one** core, the players have the others.

    dotnet run --project Tools/Relay.Load -c Debug -p:Optimize=true -- run --matches 8 --core 1

**Late** means: a tick began more than 10 ms after its time. **A whole tick late** (33 ms) is what a player feels. **Smooth** means: none a whole tick late, and at most 1 in 1,000 late.

| Matches on one core | How they began | Late | A whole tick late | Worst | Load of the core | |
|---|---|---|---|---|---|---|
| 1 | | 1 of 26,999 | 0 | 13 ms | 2% | smooth |
| 8 | all at once | 1 of 215,992 | 0 | 21 ms | 9% | smooth |
| 16 | one every 15 s | 0 of 201,568 | 0 | 5 ms | 31% | smooth |
| 16 | all at once | 3 of 432,528 | 0 | 16 ms | 24% | smooth |
| **32** | **one every 12 s** | **0 of 575,936** | **0** | **5 ms** | **44%** | **smooth** |
| 48 | one every 10 s | 288 of 1,036,704 | 3 | 48 ms | 72% | nearly |
| 64 | all at once, without the two settings below | 9.5% | 51,151 | 2.9 s | 90% | no |

- **So 32 matches fit on one core of GitHub's machines** and 48 are too many. A rented core is often shared with strangers, so plan with **half of that: 16 on a core**. The service allows 8 on the whole machine.
- **The start is what hurts, not the playing.** A tick takes 0.2 to 0.4 ms of its 33. But a new match server has to be made ready by .NET first, and that cost 3 to 5 s of a core. Twenty that began at the same moment
  held each other up for half a second. Two things in the box shorten it to 1.2 to 1.6 s and take the hitches away: the code is compiled ahead, and .NET's two helpers for long-running programs are off
  (`DOTNET_TieredPGO`, `DOTNET_gcConcurrent`).
- **Bots cost nothing worth counting.** One person with five bots: 1.2 to 1.8% of a core, the same as six people.
- **Memory:** 130 to 145 MB for each match on some of the machines and 180 to 210 on others, with the same program. We do not know why. Plan with 210.

**Network.** With the headers of UDP and IP, but without what Steam's encryption will add, which we have not measured:

| | Our own bytes | On the wire |
|---|---|---|
| Each player hears | 4.2 KB/s in 20 packets | 4.9 KB/s |
| Each player sends | 2.3 KB/s in 30 packets | 3.4 KB/s |
| One match of 15 minutes, server sends | 23 MB | **27 MB** |
| 100 matches | 2.3 GB | 2.7 GB |
| 8 matches without a pause for a month | | about 610 GB |

A player needs less than a video call in bad quality. The game is never held back by the bandwidth of a home line, only by its ping and its hiccups.

**Which machine:** 2 cores, 4 GB, x64, any Linux with Docker, 20 GB of disk. The one thing worth paying for is a core of its own ("dedicated"), if a shared one turns out to stutter. `relay-load` on the rented machine
answers that in 20 minutes, before anybody plays there.

## The box

`deploy/Dockerfile` packs the room service and its match servers into one image, about 100 MB to download. `deploy/compose.yml` runs it.

| | How |
|---|---|
| No root | The user `app` that .NET's image brings. He owns nothing, the disk of the box is read-only, all special rights are dropped |
| Healthy? | Every 10 s it is asked about a room as a stranger would. "Sign in first" is the right answer. Three wrong ones in a row and Docker calls it unhealthy. Docker alone does not start it again for that, only when it ends |
| A clean end | See below |
| Logs | On the standard output. No session, seat token or room code is ever in it: a test plays a match and looks for every one that was handed out. Docker keeps 100 MB |
| A release today | **Refuses to start, on purpose:** it cannot tell who a player is and has no network for matches until Steam. So nobody can put an open server on the internet by accident |
| The debug build | Starts, with a stand-in that believes everyone. It answers only *inside* of its own container, whatever ports are opened |

**Tried on GitHub's machine** ([the run](https://github.com/Confluence-mgmt/project-relay/actions/runs/51352929728)): the box was healthy after 7 s. Six friends signed in, opened a room, picked and began a match.
A minute later the box was told to end. Somebody who came then was refused with `ServiceIsEnding`. The match went on to its end after 15 minutes, all six fetched the result, and the box ended by itself. None of the 13
secrets was in the log. A second signal ended it at once, `RELAY_LAST_MINUTES` ended a match that was not over, a service that was killed ended the box, and the log said so each time.
With one match in it the box took 165 to 231 MB of memory and 2% of a core.
Not tried: `compose.yml` on a real host. Docker only read it and found it right.

## What an update does

1. **The box is told to end,** and passes that on. From this moment the service opens no new rooms and begins no new matches, and says why (`ServiceIsEnding`, and `isEnding` in the room).
2. Matches that are played or loading go on to their end, after about 15 minutes at most. If one is not over after 20, it is ended.
3. Twenty seconds after the newest result, so that everybody can fetch it, the service ends and the new box starts. When nothing is played it ends at once.
4. A second signal ends everything at once. Those matches are void.

| Who | What he notices |
|---|---|
| In a match | Nothing |
| Picking a hero | He is back in the open room and is told that the service is ending. When it has ended the room is gone |
| In a room | He sees that it is ending. The room is gone afterwards, and he opens a new one |
| Wants to play in those minutes | He is told to come back in a few minutes. No match is begun that would be lost |
| Has the old game | If the rules or the messages changed, he is told `WrongVersion` and has to update first |

**Best:** update when nobody plays, because for up to 20 minutes nobody can begin. With a second box
beside the first one and a front door that sends new rooms to the new one, nobody would wait at all. For one group of friends that is too much.

If the machine itself goes down, all matches are void and all rooms are gone. Results are only in memory until T-101.

## What is still open

| | Who or what |
|---|---|
| The price of B, and all prices once more on the day we rent | Whoever may open the pages. Write the date beside each |
| The city | The pings of the real testers |
| Steam, for identities and for a network that leaves the machine | Michael accepts Valve's agreement, then its ticket. Everything here has to be measured again with it |
| Certificates, a name on the internet, a database for results | When it leaves this machine ([SERVICE.md](SERVICE.md)) |
| Load on the real machine | `relay-load` there, before the first evening |
