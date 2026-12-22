# Prompts to paste

## 1. Kick-off (first message in a new project)

```
You are the orchestrator for this project. Read AGENTS.md, then SPEC.md.

Do these in order:
1. Ask me every question you need answered to build this, in one batch. Only
   questions where a wrong guess would cost real rework.
2. Fill in scripts/check.sh so one command builds the project and runs its tests.
3. Write docs/ROADMAP.md: phases, each with a finish line a person can check.
4. Write the Phase 1 tickets in docs/tickets/, cut for parallel lanes as
   AGENTS.md describes. Record the lanes in the roadmap.
5. Show me the roadmap and the lane plan. When I say go, start the loop.
```

## 2. Going away

```
I am away for <N> hours. Away mode, as AGENTS.md describes. Do not wait on me.
Report when I am back.
```

## 3. Back

```
I am back. Give me the report: what merged, what is open, what you decided
without me (from QUESTIONS.md), and what needs my answer now.
```

## 4. Speed check (use after ten or so tickets)

```
Do not stop the ticket in flight. Measure first: for the last ten merged
tickets, where did the time go? Split it into writing, waiting on the check,
review rounds, re-work after a failed check, queued behind another ticket,
and waiting on me. Then give me the top three changes that raise speed with
no loss of correctness, each with its evidence and what could go wrong.
Change nothing until I choose.
```

## 5. New phase (not needed: the loop now moves on by itself)

```
Phase <N> has reached its finish line. Write its handoff in PROGRESS.md,
write the next phase's tickets cut for parallel lanes, show me the lane plan,
then continue.
```
