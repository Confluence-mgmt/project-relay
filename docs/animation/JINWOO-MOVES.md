# Jinwoo's moves

T-078, 22 December 2026. On his own body (T-075), with effects. Clips in `Tools/animation/clips`, effects in `Tools/effects`.
Films and sheets are outside the repo: `/home/claude/keep/jinwoo-moves/`.

## What he does

| Clip | Ticks | Lands | What you see |
|---|---:|---|---|
| `jinwoo_idle` | 72, loops | | Low and side on, lead fist far out, rear fist at the ribs. Breathes, sinks, draws a small circle with the lead fist |
| `jinwoo_run` | 19, loops | | Leans in, gauntlets swing wide |
| `jinwoo_basic_r` | 22 | 6 | A spear: coil, step in, straight right |
| `jinwoo_basic_l` | 22 | 6 | A sweep: opens to the left, wide hook |
| `jinwoo_q` and 8 directions | 57 | 5, 14, 23, 32, 48 | Straight, hook, body, rising, long load, cross |
| `jinwoo_w` | 18 | opening 0 to 5 | Forearms crossed on tick 1.5. Upper body only, he may walk |
| `jinwoo_w_block` | 24 | on a confirmed block | Driven back, then tears the arms open, fists burn |
| `jinwoo_e` | 18 | moves 0 to 6 | A low arrow, fists behind, brakes into a loaded stance |
| `jinwoo_r` | 45 | kick out 24, dragon 27, lands 36 | Spring, leap, one tight turn, heel, hangs in the air, low landing |
| `jinwoo_stun` | 40, loops | | Head and arms hang, no guard |
| `jinwoo_death` | 48, holds the end | | Thrown back, knees, one look up, falls |
| `jinwoo_victory` | 70, holds the end | | Gauntlets together once, then one fist to the sky |

All 20 files pass the checks, and the tests read the hit ticks from `JinwooKit.cs`, so a changed number there turns them red.

## In Unity (for T-073 and its follower)

- Generic or Humanoid both work for him alone. Humanoid drops the cloth bones, so use **Generic** for Jinwoo, or play the cloth on its own layer.
- Skirt and sash are now inside the clips (`relay_anim/cloth.py`). No spring bones needed. In a blend they simply blend.
- W is an upper-body layer over run and idle. Q uses the 2D blend of its eight directions. Everything else is whole body.
- E and R stay in place, the simulation moves him. R's height and turn are on the pelvis in the clip.
- After its last hit a basic attack may be cut at once by a walk order: blend over 3 ticks.
- Stun and death interrupt everything, blend in over 2 ticks.
