# Where our matches run

T-115, 23 December 2026. Nothing is rented, hosted or registered. The load was measured on GitHub's machines. Prices and pings
were looked up on 23 December 2026 and carry their source. What is still marked `OPEN` nobody has read yet.

## For Michael

**A small machine is plenty.** One whole match with six players needs about 2% of one processor core and 130 to 210 MB of memory. A machine with 2 cores and 4 GB runs the 8 matches at once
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
five times a second, use every button, fight, run and die. All servers share **one** core. The players run on whichever of the four is free, that one included, so they take a little from the servers too.

**Late** means: a tick began more than 10 ms after its time. **A whole tick late** (33 ms) is what a player feels. **Smooth** means: none a whole tick late, and at most 1 in 1,000 late.

**As in the box:** the same build and the same settings of .NET as `deploy/Dockerfile`. Whole matches of 15 minutes, one begun about every 14 s: 12 s of pause and the time until the new server is ready.

    dotnet publish Tools/Relay.Load -c Debug -p:Optimize=true -r linux-x64 --self-contained false -p:PublishReadyToRun=true -o /tmp/load
    export DOTNET_gcServer=0 DOTNET_gcConcurrent=0 DOTNET_TieredPGO=0 DOTNET_EnableDiagnostics=0
    dotnet /tmp/load/Relay.Load.dll run --core 1 --matches 32 --apart 12

| `run --core 1 ...` | All of them at the same time for | Late | A whole tick late | Worst | Load of the core | |
|---|---|---|---|---|---|---|
| `--matches 1` | 15 min | 0 of 26,999 | 0 | 2 ms | 2% | smooth |
| `--matches 8 --apart 12` | 13 min | 0 of 217,792 | 0 | 5 ms | 15% | smooth |
| `--matches 16 --apart 12` | 11 min | 0 of 434,623 | 0 | 6 ms | 29% | smooth |
| **`--matches 32 --apart 12`** | 7 min | **0 of 866,130** | **0** | 6 ms | 68% | **smooth** |
| the same on another machine | 7.5 min | 6 of 865,124 | 0 | 15 ms | 58% | smooth |
| `--matches 48 --apart 12` | 3.5 min | 62 of 1,303,306 | 1 | 35 ms | 75% | all but one tick |

The load is what all matches need together while all are played.

**The plain build, all matches begun at the same moment.** The worst that can happen, and not how the box runs: `dotnet run --project Tools/Relay.Load -c Debug -p:Optimize=true --` and then

| `run --core 1 ...` | Length | Late | A whole tick late | Worst | |
|---|---|---|---|---|---|
| `--matches 1` | 15 min | 1 of 26,999 | 0 | 13 ms | smooth |
| `--matches 8` | 15 min | 1 of 215,992 | 0 | 21 ms | smooth |
| `--matches 16` | 15 min | 82 of 433,603 | 40 | 170 ms | no |
| `--matches 32` | 15 min | 5,559 of 864,626 | 3,258 | 483 ms | no |
| `--matches 64 --seconds 420` | 7 min | 76,206 of 805,922 | 51,151 | 2.9 s | no |

Runs: [as in the box](https://github.com/Confluence-mgmt/project-relay/actions/runs/51394310321), [plain](https://github.com/Confluence-mgmt/project-relay/actions/runs/51294981129) and
[plain with 64](https://github.com/Confluence-mgmt/project-relay/actions/runs/51297348224). Each line is one run on one of GitHub's machines, and those are not all the same.

- **So 32 matches fit on one core of GitHub's machines** when they do not all begin at once. With 48 one single tick of 1.3 million was too late, so there is little room left. A rented core is often shared with strangers, so plan with **half of that: 16 on a core**. The
  service allows 8 on the whole machine.
- **The start is what hurts, not the playing.** A tick takes 0.2 to 0.6 ms of its 33. But .NET has to make a new match server ready first, and in the plain build that cost 3 to 5 s of a core. Many that begin at the same
  moment hold each other up in their first minute. Two things in the box shorten it to 1.3 to 2.1 s: the code is compiled ahead, and two helpers of .NET for long-running programs are off
  (`DOTNET_TieredPGO`, `DOTNET_gcConcurrent`). With both, 16 at the same moment were smooth as well ([run](https://github.com/Confluence-mgmt/project-relay/actions/runs/51299232798): 3 late of 432,528, none a whole tick).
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
answers that in 25 minutes, before anybody plays there.

## The box

`deploy/Dockerfile` packs the room service and its match servers into one image, about 100 MB to download. `deploy/compose.yml` runs it.

| | How |
|---|---|
| No root | The user `app` that .NET's image brings. He owns nothing, the disk of the box is read-only, all special rights are dropped |
| Healthy? | Every 10 s it is asked about a room as a stranger would. "Sign in first" is the right answer. Three wrong ones in a row and Docker calls it unhealthy. Docker alone does not start it again for that, only when it ends |
| A clean end | See below |
| What is in it | Both images it is built from are named by their content (digest), and the packages by their lock files, so the same commit gives the same box. The price: .NET's security fixes come in by hand, a new digest in the Dockerfile |
| Logs | On the standard output. No session, seat token or room code is ever in it: a test plays a match and looks for every one that was handed out. Docker keeps 100 MB |
| A release today | **Refuses to start, on purpose:** it cannot tell who a player is and has no network for matches until Steam. So nobody can put an open server on the internet by accident |
| The debug build | Starts, with a stand-in that believes everyone. It answers only *inside* of its own container, whatever ports are opened |

**Tried on GitHub's machine** ([the run](https://github.com/Confluence-mgmt/project-relay/actions/runs/51394822076)): the box became healthy. Six friends signed in, opened a room, picked and began a match.
A minute later the box was told to end. Somebody who came then was refused with `ServiceIsEnding`. The match went on to its end after 15 minutes, all six fetched the result, and the box ended by itself. None of the 13
secrets was in the log. A second signal ended it at once, `RELAY_LAST_MINUTES` ended a match that was not over, a service that was killed ended the box, and the log said so each time.
With one match in it the box took 165 to 231 MB of memory and 2% of a core.
`compose.yml` started it too, and gave up after five tries with a release that refuses. `deploy/box-test.sh` does all of this again in about 22 minutes. Not tried: a real host.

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

If the machine itself goes down, all matches are void and all rooms are gone. The box is not started again by itself then: somebody has to say `docker compose up -d`. Results are only in memory until T-101.

## What is still open

| | Who or what |
|---|---|
| The price of B, and all prices once more on the day we rent | Whoever may open the pages. Write the date beside each |
| The city | The pings of the real testers |
| Steam, for identities and for a network that leaves the machine | Michael accepts Valve's agreement, then its ticket. Everything here has to be measured again with it |
| Certificates, a name on the internet, a database for results | When it leaves this machine ([SERVICE.md](SERVICE.md)) |
| The restart rule, again before we rent | With `on-failure:5` the box does not come back by itself after the host restarts. `unless-stopped` would, but it would also try for ever when a box refuses to start |
| Load on the real machine | `relay-load` there, before the first evening |

## Order of an update (review of T-143)

1. Update the service first, then the game. An older game on a newer service works, because unknown fields are ignored. A newer game on an older
   service does not: it says "line lost" where the truth is "wrong version".
2. Raise `GameVersion.Build` only when an older game must no longer play.
