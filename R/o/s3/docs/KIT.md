# Loop Kit (relaxed)

A starter folder for building any project with AI agents: hand over a spec, get tickets,
parallel workers, a reviewer, and a loop that keeps going while you are away.

This is the relaxed version. It is for games, experiments and public side projects.
It is not for anything that holds money or real user data. See `docs/STRICT-MODE.md`.

## How to use it

1. Copy this whole folder and rename it to your project name.
2. Write what you want in `SPEC.md`. Rough is fine.
3. Open the folder with your agent (Claude Code or any other) and paste the kick-off
   prompt from `START.md`.
4. Answer its questions once. After that it runs on its own.

Going away: paste the "away" prompt from `START.md` with how long. It stops asking,
makes the reasonable call, writes down what it decided, and reports when you are back.

## What is in the folder

| File | What it is for |
|---|---|
| `SPEC.md` | What you want built. You write this. |
| `START.md` | The prompts you paste: kick-off, away, back, speed check. |
| `AGENTS.md` | The rules every agent follows. `CLAUDE.md` points to it. |
| `PROGRESS.md` | Where the work stands right now. Short. |
| `QUESTIONS.md` | Things waiting on you, and calls made while you were away. |
| `docs/ROADMAP.md` | Phases, each with a finish line and its lanes. |
| `docs/tickets/` | One file per ticket. |
| `docs/decisions/` | One page per real decision. |
| `docs/MUST-HOLD.md` | The few things that must never break. |
| `docs/LESSONS.md` | Mistakes that happened twice and the check that now stops them. |
| `scripts/check.sh` | The one command that proves the work. |
| `.claude/agents/reviewer.md` | The independent reviewer. |
| `optional/` | A GitHub check you can switch on later. |

## What is relaxed compared with a production setup

| Production setup | This kit |
|---|---|
| Private repo, protected main, several required checks | Any repo or none. One command, `scripts/check.sh`. |
| Reviewer plus an attacker-style second reviewer | One reviewer. |
| A person approves every merge | The agent merges when the check and the reviewer pass. |
| Decision record for every choice | Only for choices that are hard to undo. |
| Long must-hold list with a test per line | Three to five lines. |

## What is kept, because it is what makes the loop work

- Build backwards from what the user sees.
- One command proves the work. Nothing is "done" until it passes.
- Tickets are cut so several agents can work at once without touching the same files.
- The agent that wrote the code never reviews it.
- A mistake that happens twice becomes an automatic check, not another written rule.
- Progress notes stay current, so a brand new session can pick up from the files alone.
- Things that cannot be undone always wait for you.
