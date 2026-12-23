# Project Relay

A top-down 3D PC game: two teams of three, two lanes, one jungler each, one contested boss.
V1 is six playable heroes, delivered through Steam Playtest.

Early development. Nothing here is playable yet. Public to read; no licence is granted to reuse it.

| Read | For |
|---|---|
| `SPEC.md` | What is being built. The full specification |
| `docs/RULINGS.md` | Where the spec was unclear or changed, and what holds |
| `docs/ROADMAP.md` | The phases and their finish lines |
| `PROGRESS.md` | Where the work stands today |
| `AGENTS.md`, `docs/LOOP.md` | How the work gets done |
| `docs/PROMPTS.md` | What Michael pastes: away, back, speed check, new phase |
| `docs/ARCHITECTURE.md` | How the code is laid out |

```
bash scripts/setup.sh    # once: installs the pinned .NET SDK, and says what else is missing
bash scripts/check.sh    # proves the work: rules, build, tests
```

You need git, and on Windows Git Bash, which comes with [Git for Windows](https://git-scm.com/download/win). Linux and Windows on x64 are supported, Mac and other
processors are not. `setup.sh` brings .NET into `~/.dotnet` without an administrator. On Windows it may also write a small `python3` there that calls your installed Python, because
our scripts ask for that name. It looks for the rest and prints the command for whatever is missing. The `winget` commands accept the licences of those programs for you:

| Needed | For |
|---|---|
| curl | downloading .NET |
| Python 3.9 or newer | the project rules |
| Node 20 or newer | the tests of the replay page |
| libicu, only on Linux | .NET does not start without it |
| PowerShell 7 (`pwsh`), if you like | the tests also read our Windows scripts. Without it they say so and go on |

The game itself also needs Unity, on Windows: `scripts/unity-setup.ps1`.
