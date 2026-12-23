# Phase 1, what is proven and what is open

23 December 2026, ticket T-016. The words are those of SPEC section 24: **passed**, **failed**, **blocked**, **not run**, and **reported** for what a person told us and no
file here can show.

## For Michael, in plain words

**Proven:** the core of the game does what Phase 1 promised. A fresh copy of the project builds and passes all its tests on a Windows and on a Linux machine. Two players in one
match were shown the same HP every single time. A whole 15 minute match, played by the server on Windows, plays back on Linux to exactly the same state on every one of its 27,001 ticks.

**How that was tested:** the two players were bots, on one machine and without any delay on the line. And every match used the debug server, because the release server has no network until Steam is in.

**Open:**
- The game with its graphics was built on your PC, but not from a brand new copy.
- One test of the picture (PlayMode) failed on your PC. It is fixed since (`999a65e`), but the fix has not run there yet.
- A brand new machine needs two programs that our setup does not install, and on Windows also .NET itself. Ticket T-107 deals with that.
- How many of your hours and how much of your Claude usage this took, nobody wrote down.

## What was asked and what was seen

| Asked for | Result | Seen |
|---|---|---|
| Brand new clone: setup and `scripts/check.sh` on Linux | passed | 1,440 tests, none failed, none skipped |
| The same on Windows | passed | The same 1,440 tests. .NET was there already |
| Setup on a machine without .NET, Linux | passed, with two programs installed by hand first | See "What a new machine needs" |
| Setup on a machine without .NET, Windows | **failed** | `setup.sh` ends with "OS name could not be detected" |
| Server package, release | passed on both | 78 MB for Windows, 80 MB for Linux, .NET inside, without `Relay.DevNet` |
| Windows package of the game | reported, and **not from a brand new clone** | Michael's PC, 137 MB. See "On Michael's PC" |
| A match on the Windows server verifies on Linux with the same checksums | passed | 902 of 902 checksums in the file, and 27,002 of 27,002 states worked out on both |
| The same the other way round, Linux to Windows | passed | 902 of 902, and 27,002 of 27,002 |
| Two clients agree on every HP value | passed | 239,343 values that both were shown, none different |
| Two windows on one PC | reported | Michael played the duel on 22 December and a whole match against bots on 23 December |
| Release server runs a match (X01) | **blocked** | It has no network until Steam, and says so. All matches here used the debug server |
| Control service (X01) | not run | Does not exist yet. The ticket leaves it out |

## The run

| Field | Value |
|---|---|
| Feature and test | `platform`, X01 without the control service. Section 27, week 2 |
| Build | commit `c231c6a310886ac63c53c85e9f43840e04293755` on main, game version 1 |
| Rules | relay-1.30 |
| Seed | 16, for all four matches |
| Machines | GitHub's `windows-latest` (Windows Server 2025, image 20261213.340.1) and `ubuntu-latest` (Ubuntu 26.04, image 20261214.36.1), 4 cores each, no graphics card driver, .NET SDK 10.0.405 |
| Conditions | A server and two clients, three processes on one machine, over the local test network without added delay or loss. The clients are the duel bots |
| Duel | Jinwoo against Jinwoo with every button from the start, map `crossroads`, to the first death |
| Whole match | Map `crossroads-full` with minions, gates and camps. Two clients play Jinwoo, regular bots Braum and Kite on both sides |

### Times, in seconds

| Step | Windows | Linux |
|---|---|---|
| Clone | 4.8 | 1.2 |
| `scripts/setup.sh`, .NET is there | 0.2 | 0.0 |
| `scripts/check.sh` | 316 | 256 |
| Server package, release | 3.3 | 2.3 |
| Server package, debug | 4.5 | 3.2 |
| Duel | 24 | 22 |
| Whole match | 931 | 929 |

The packages come after the check, so their parts were downloaded and partly built by then. From nothing they take longer.

### The four matches

| Played on | Match | Ticks | Orders | Result | Final HP, seats 0 to 5 | Last checksum |
|---|---|---|---|---|---|---|
| Windows | Duel | 578 | 22 | Blue, hero defeated | 376, 1200, 1200, 0, 1200, 1200 | `731063694d2f997a` |
| Windows | Whole match | 27,001 | 4,127 | Red, on points | 0, 1124, 1220, 832, 1539, 698 | `18521949863a96b6` |
| Linux | Duel | 528 | 23 | Red, hero defeated | 0, 1200, 1200, 380, 1200, 1200 | `cf173511b3000419` |
| Linux | Whole match | 27,001 | 3,686 | Blue, on points | 0, 1470, 1220, 0, 0, 1124 | `f4b7e77c02234a27` |

The same seed gave another match on each machine. That is right: the clients are real programs with a real clock, so their orders arrive on other ticks. The same seed **and
the same orders** give the same match, and that is what the replays show.

**Windows to Linux.** Each machine wrote down the checksum after every tick and not only the one a second that the replay holds. The files from both machines are the same byte for byte,
for all four matches. `relay-tools replay-verify` says "Match" for each.

### Every HP value

Each client wrote down every HP value it was shown: heroes, gates, cores and camps. Snapshots go out every second tick, and both clients got every one.

| Match | Blue was shown | Red was shown | Shown to both | Different | Against the server's replay |
|---|---|---|---|---|---|
| Windows, duel | 988 | 988 | 236 | 0 | 1,976 compared, 0 different |
| Windows, whole match | 149,481 | 150,141 | 120,120 | 0 | 299,560 compared, 0 different |
| Linux, duel | 884 | 884 | 184 | 0 | 1,768 compared, 0 different |
| Linux, whole match | 150,668 | 149,560 | 118,803 | 0 | 300,151 compared, 0 different |

- A player is only shown an enemy he can see, so most values go to one side only. Those were compared with the replay.
- 62 and 77 values could not be compared with the replay: camps that had just died, shown with 0 HP for half a second when the replay has already taken them away.
- **Minions are not in this count.** Each team has its own numbers for them, on purpose, so they cannot be matched by number.

Tests that check the same on every change: `DuelTests.Everyone_agrees_on_hp` (140 ms of ping, 2% loss, final HP and every hit), `DuelCommandTests.Three_processes_agree`
(three real processes) and `DuelTests.A_duel_on_the_real_map`. They ran in the check above, on both machines.

## What a new machine needs

GitHub's machines have .NET already, so setup was also tried on empty ones.

| Machine | `setup.sh` | `check.sh` |
|---|---|---|
| Debian 12 with Node 24 and libicu, without .NET | passed, 9 s, .NET downloaded | passed, 191 s, the same 1,440 tests |
| Bare Ubuntu 24.04 with git, curl, python3 | **failed**: .NET stops without the program library `libicu` | failed for the same reason |
| The same with `libicu74` | passed, 6 s | **failed**: 4 tests of the tools. The two that the log shows need Node 20 or newer, and with Node all four pass |
| Windows without .NET on the path | **failed**: Microsoft's `dotnet-install.sh` does not know Windows | not run |

On the Debian machine the check was not told that it runs at GitHub. One test insists on PowerShell 7 at GitHub, and elsewhere only says that nobody has read the `.ps1` files.

Neither program is named in `README.md` or installed or checked by `scripts/setup.sh`. **Ticket T-107:** `setup.sh` looks for `libicu`, `python3` and Node 20 and says what is missing,
and on Windows it uses Microsoft's `dotnet-install.ps1`, or says that .NET must be installed first.

## On Michael's PC

Reported by the orchestrator on 23 December, from the run of T-091. No log of it is in the repo.

| Field | Value |
|---|---|
| Build | commit `0848f320`, on the branch of T-091 before it was merged. Rules relay-1.29 |
| Editor | Unity 6000.3.31f1 |
| EditMode | 111 of 111 passed |
| PlayMode | 7 of 8 passed. One **failed**, a test about a tuple. Fixed in `999a65e`, which has not run there yet |
| Duel and release build | passed, 137 MB |
| Played | The duel on 22 December, a whole match against bots on 23 December |

This is an older build than the one in the cloud run, with other rules, in the folder Michael always uses. So one thing is still open: **the Windows package from a brand new clone, with its time.** It
belongs to the next run on the PC that is needed anyway, and takes no testing by Michael.

## Hours, waiting and usage

Section 27 asks for the first two weeks. The project is one day old: the first commit was on 22 December at 05:34 UTC, and these numbers were read on 23 December at 05:51 UTC.

| Asked for | Known |
|---|---|
| Elapsed time | 24.3 hours. The Unity duel (T-015), the last part of the week 2 line, was merged after 10.6 hours |
| Michael's hours | **Not known.** Nobody wrote them down, and commits do not show them |
| Waiting time | From opening a pull request to its merge, for the 73 merged ones: half within 40 minutes, 59 minutes on average, 242 at most. This holds review, checks and repairs. What waited on Michael is not known |
| Machine time at GitHub | 1,146 finished or running runs, about 84 hours from start to end, waiting in line included. Free while the repo is public |
| Claude usage | **Not known.** An agent cannot see it. It stands in Michael's account |
| Money spent | **Not known** from the repo |
| Could a second person install and play it alone? | Not tried |

So the monthly projection of section 27 cannot be made. For it, somebody has to note three numbers once a week: Michael's hours, the usage shown in his Claude account, and what was bought.

## Where the files are

| What | Where |
|---|---|
| The four replays | Branch `claude/run-T-016-proof`, folder `proof/made/`, commit `6a022b3b`. For good, as long as the branch stays |
| The programs that made and compared them | The same branch, folder `proof/` and `.github/workflows/phase1.yml`, run from commit `aa5e1828` |
| Logs | [Run 51259866651](https://github.com/Confluence-mgmt/project-relay/actions/runs/51259866651) |
| HP lists, checksums of every tick, server logs | Its artifacts `phase1-windows` and `phase1-linux`, until 23 March 2027 |
| Setup on empty machines | Branch `claude/run-T-016-setup`, runs 51263926809 (Windows), 51264689768 and 51264879466 (Ubuntu), 51266644032 (Debian) |

| Replay | SHA-256 |
|---|---|
| `windows-duel.replay` | `ef005f8a7cb75574bf5a1eadb4c5884c49f1708d546309b20c6b1ea6a4b05b98` |
| `windows-match.replay` | `3629eb52dc8e2e14713d3bf9b44cc3ef4913465298df467bb7bbe216ece3b55b` |
| `linux-duel.replay` | `5506300afff4949ea115fa6192066a8222a0488af0e8d3e7e287eafb5543a5b7` |
| `linux-match.replay` | `47ec09cefe2a8e14dbbf86da22ddf2f73822762ea7cdb5c3bc1257713563c277` |

To check one again: take commit `c231c6a3`, because newer rules refuse it, and run
`dotnet run --project Tools/Relay.Tools -- replay-verify windows-match.replay`.
