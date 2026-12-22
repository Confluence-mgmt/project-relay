# Rules for every agent in this project

Relaxed setup for a side project. Keep it light, keep it correct.

## The idea in four lines

1. An agent is only as good as the place it works in. Keep this folder in order.
2. Prove your work with one command a person can run: `scripts/check.sh`.
3. A mistake that happens twice becomes an automatic check. It does not become one more rule here.
4. Measure before adding agents. More agents on a slow loop is more slow work.

## Roles

| Role | Does | Never does |
|---|---|---|
| Orchestrator | Reads the spec, writes the roadmap and tickets, starts one worker per ticket, merges, keeps PROGRESS.md and QUESTIONS.md current | Writes product code |
| Worker | One ticket, one branch. Tests first, then code, then runs the check | Reviews its own work. Touches files its ticket does not own |
| Reviewer | Reads the diff against the ticket. Approves or asks for changes | Reviews code it wrote. Fixes the code |

Start with these three. Add a role only when the numbers from a speed check show it pays for itself.

## From spec to tickets

1. Start from `SPEC.md`. Write down what the user sees and does, step by step. Build backwards from that.
2. `docs/ROADMAP.md`: a few phases. Each has a finish line a person can check by using the thing.
3. Write tickets for the current phase only.
4. Cut tickets for parallel work:
   - Many small tickets that only add new files. These run at the same time.
   - One integration ticket per feature that owns every shared file (entry point, config, routes, the manifest). These run one after another.
   - Two tickets in flight never own the same file.
5. Mark each ticket parallel or serial and record the lanes in the roadmap.

## The loop

1. Take the next ticket whose blockers are merged. Start every parallel ticket that is free, one worker thread each.
2. Worker: write the failing test, make it pass, run `scripts/check.sh` before pushing.
3. Reviewer: one independent pass. At most two rounds, then it goes to `QUESTIONS.md`.
4. Orchestrator: merge when the check passes and the reviewer approves. No person needed.
5. Act on a finished result within minutes. A green or red result that sits is the biggest waste there is.
6. Plan the merge order. Only the next ticket in line takes the latest main.
7. After every merge, update `PROGRESS.md`. Then go to step 1.

## Keeping the loop alive

Michael's standing rules, 22 December 2026. Something should always be working: a builder, a reviewer or a merge.

1. Never end a turn while a ticket is free or a worker is running.
2. Workers run in the background. While all are busy, wait inside the turn for the next result.
3. No time cap on a run.
4. Stop only when every ticket is merged, every remaining ticket waits on Michael, at a one-way door, or at the
   usage limit.
5. Before any stop, write the reason and the time in `PROGRESS.md`, and set a 10-minute wake-up back into the same
   session if there is a tool for it.
6. Update the heartbeat line in `PROGRESS.md` at least every 15 minutes (`scripts/heartbeat.sh`). A backstop run takes
   over only when the heartbeat is over 20 minutes old.

Check-ins come back into the same chat. Never use a scheduled task that opens a new chat for this.

## Here mode and away mode

The first line of `PROGRESS.md` says which one is on.

**Here (default):** ask when a wrong guess would cost real rework. Batch the questions.

**Away:** do not ask and do not wait.
- Take the most reasonable reading and keep going.
- Write each call you made in `QUESTIONS.md` under "Decided while you were away", with what you chose and how to undo it.
- If a ticket is truly blocked, park it, write why, and move to the next free ticket.
- Stop only for the one-way doors below. Prepare everything up to the last step and leave it.
- When the person is back, give the report: merged, open, decided, needs an answer.

## One-way doors (always wait for the person, in both modes)

- Spending money, or anything with a payment method.
- Publishing or deploying where the public can see it.
- Deleting data, or deleting files outside this folder.
- Force pushes or rewriting history.
- Creating accounts, or handling keys, tokens or passwords. Secrets never go in a file or a message.
- Sending a message to a person.

## Rules that are easy to break

- Never delete, skip or weaken a test to get a pass.
- Stay in the files your ticket owns.
- If a document disagrees with the code about how the code works, the code is right. Say so.
- Stuck rule: two failed tries at the same problem means stop, write what you tried, and change approach or park the ticket.
- No agent reads every ticket. A worker reads its own ticket, `docs/MUST-HOLD.md` and the files it touches.
- `PROGRESS.md` is current state only, under 80 lines. Old history goes in `docs/archive/`.
- A decision record is one page, written once, and only for a choice that is hard to undo.
- Use a cheaper model for notes and summaries if you have one. Code, tests and review stay on the strongest.

## Project Relay specifics

- `docs/RULINGS.md` beats `SPEC.md` where the two differ. Nothing else does.
- Before any ticket that stores a Steam identity, a player report or a match record about a real person,
  switch to `docs/STRICT-MODE.md`. The roadmap marks where.
- The repo is public. Bought or restricted assets, licence files and keys never go in it.
- The simulation uses whole numbers only: no floats, no clock, no engine. A test enforces it.
- Shared game code is C# 9 on .NET Standard 2.1, because Unity compiles the same files.
- `Machine: pc` tickets need Unity on Michael's PC. A cloud run leaves them alone.
- A second model is never the second person. Gates that name viewers, testers or Michael wait for people.
- Workers never edit `docs/tickets/README.md`, `PROGRESS.md` or `QUESTIONS.md`. The orchestrator does.

## Where things are

- `docs/LOOP.md` what an hourly run does, step by step.
- `docs/ARCHITECTURE.md` how the code is laid out and which part may use which.
- `docs/RULINGS.md` unclear or changed parts of the spec, settled.

- `SPEC.md` what the person wants. Read-only for agents unless asked.
- `PROGRESS.md` where the work stands.
- `QUESTIONS.md` what waits on the person, and what was decided without them.
- `docs/ROADMAP.md` phases, finish lines, lanes.
- `docs/tickets/` one file per ticket. `_TEMPLATE.md` is the shape.
- `docs/decisions/` one file per decision.
- `docs/MUST-HOLD.md` what can never break.
- `docs/LESSONS.md` repeated mistakes and the check that stops each.
- `scripts/check.sh` the one command that proves the work.
