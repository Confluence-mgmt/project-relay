# Rules for every agent in this project

Relaxed setup for a side project. Keep it light, keep it correct.

## Rule number one: borrow first

Michael, 22 December 2026. Before making anything, look on the web for the best thing that already exists: models,
animation, effects, sound, icons, map pieces, shaders, tools, code, and how good games solved it. Start from the best
one that fits the vision and may be used. Customise it from there. Make it from scratch only when nothing fits, and say so.

- Every ticket names what it borrows, or what was looked at and why it did not fit.
- What is borrowed must match the look of the rest. Ten good things from ten places can still look bad together.
- Record source, licence and price in `docs/assets/`. Buying is Michael's decision. Bought files never enter a public repo.
- Never copy another game's characters, art, map or code.

## Rule number two: decide, do not ask

Michael, 22 December 2026. He runs the project. He is not a game developer, so do not hand him professional questions.
Ask what the best teams would do, look it up, weigh the pros and cons, measure our own numbers, decide, write the reason
down and tell him in a line or two. Ask him only for: money, legal agreements, anything public or irreversible, and taste
(how it should look, sound and feel). For taste, show him two or three real options instead of describing them.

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
3. Write tickets for the current phase only. Start the next phase's as soon as the current one has none left to take.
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

Michael's standing rules, final version, 22 December 2026.

1. Never end a turn while a ticket is free and nothing is running. Start the free tickets first.
2. Ending a turn while workers run is fine. Each worker's finish comes back as a new turn. Do not hold the turn open
   and never check on workers in a loop.
3. Keep a generous cap on turns as a safety. Never a clock limit that ends a run with work left.
4. Stop only when every ticket is merged, every remaining ticket waits on Michael, at a one-way door, at the cap, or
   at the usage limit. Write the reason in `PROGRESS.md`.
5. One chat only, ever: Michael's project chat. No schedule may start another chat. The only backstop is one reminder
   that comes back into this same chat (`docs/LOOP.md`).
6. No stop between phases, ever. When a phase has no free ticket left, write the next phase's tickets and lanes and
   start them at once, even if some of the old phase still waits on Michael. All phases in `docs/ROADMAP.md` are
   approved. One-way doors and the gates that name Michael or testers still wait, but only for the tickets they block.
7. At the start of every session, read `PROGRESS.md` and run `scripts/check.sh` before touching anything.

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
- Michael plays only big milestones (R111). Never write a ticket that waits for him to play, and never ask him to try a fix.
- A second model is never the second person. Gates that name viewers, testers or Michael wait for people.
- Workers never edit `docs/tickets/README.md`, `PROGRESS.md` or `QUESTIONS.md`. The orchestrator does.

## Where things are

- `docs/LOOP.md` how the loop runs, step by step.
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
- `docs/VISION.md` Michael's own direction for pace, skill trees and ability tests. Read it before design work, a new phase or a new hero.
- `scripts/check.sh` the one command that proves the work.
