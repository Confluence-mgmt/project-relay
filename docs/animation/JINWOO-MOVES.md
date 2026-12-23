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
| `jinwoo_basic_r_mid`, `_far`, `jinwoo_basic_l_mid`, `_far` | 22 | 6 | The same punches at 3 and 4 metres: a long lunge. His back foot stays where he really stands, his fist ends 1.7 m out instead of 1.2, fire bridges the rest |
| `jinwoo_q` and 8 directions | 57 | 5, 14, 23, 32, 48 | Straight, hook, body, rising, long load, cross |
| `jinwoo_w` | 18 | opening 0 to 5 | Forearms crossed on tick 1.5. Upper body only, he may walk |
| `jinwoo_w_block` | 24 | on a confirmed block | Driven back, then tears the arms open, fists burn |
| `jinwoo_e` | 18 | moves 0 to 6 | A low arrow, fists behind, brakes into a loaded stance |
| `jinwoo_r` | 45 | kick out 24, dragon 27, lands 36 | Spring, leap, one tight turn, heel, hangs in the air, low landing |
| `jinwoo_stun` | 40, loops | | Head and arms hang, no guard |
| `jinwoo_death` | 48, holds the end | | Thrown back, knees, one look up, falls |
| `jinwoo_victory` | 70, holds the end | | Gauntlets together once, then one fist to the sky |

All 24 files pass the checks. The tests read these numbers from `JinwooKit.cs`, so changing one turns them red: the basic's range and windup, every tick and
range of Q and the angle of its cross, W's window, angle and buff, E's dash, R's slide ticks, release and control, the dragon's speed. The lunge also reads
`HeroReleaseGraceMm` from `CombatStage.cs`. The dragon's width may grow, not shrink. Not checked: damage, cooldowns, charges, the angle of Q's first four
blows, and the metres of R's slide and flight.

## In Unity (T-088)

- The game does not import the FBX files. `python3 Tools/unity/bake.py moves` writes every pose of every clip into `moves.bytes`, and `body` writes his skin
  into `body.bytes`. The game puts the bones where they belong itself. Run it after a change of a clip, a test goes red when it was forgotten.
- Skirt and sash are now inside the clips (`relay_anim/cloth.py`). No spring bones needed. In a blend they simply blend.
- W is an upper-body layer over run and idle. Q uses the 2D blend of its eight directions. Everything else is whole body.
- E and R stay in place, the simulation moves him. R's height and turn are on the pelvis in the clip.
- After its last hit a basic attack may be cut at once by a walk order: blend over 3 ticks.
- Stun and death interrupt everything, blend in over 2 ticks.

## The rounds

| Round | What was worst | What changed |
|---|---|---|
| 1 | The old clips stood too narrow for his big gauntlets. The basic's fist moved 69 metres a second. First hits looked like red flowers | New stance, slower load, a white star first |
| 2 | Slashes ran beside the fist. Both fists burned, so nothing led. The fan was a solid block. Scraps turned dark red, like blood | One fist leads. The fan is an outline with rays. Scraps stay hot while they vanish |
| 3 | The dragon covered him from the first tick. The dash streak ran ahead of him. The block's ring looked like a gear | The dragon grows out of the heel. The streak is as long as the way he went. A smooth ring |
| 4 | Notes from outside: fan reads askew, dragon a toy that hides everything, sickle trails, candles on the shoulders, star over the fist, hanging back hand | Fan drawn from his feet with both edges and the aim. Slim dragon, mostly flame, under the heroes. Trails on the fist's real way. Aura as one skin of light. Smaller star past the fist. Back fist at the hip |
| 5 | The dragon's head was a red plastic snout. The block hid him for four ticks. The dash left flat patches. New rule: a blow may land 4 metres away | No mesh at all: a head of flame with horns and two eyes. The flash lasts 2.5 ticks, then ring and sparks. Afterimages with his own light and shade. The lunge, blended by distance. Stars over a stunned head |

## What the tests hold

`Tools/effects/tests` compare the pictures with `JinwooKit.cs`: the fan is 80 degrees and 3.2 metres, no blow is drawn further than it hits, the guard arc
is 120 degrees, the dragon is as fast as the shot and not wider, trails and dragon are gone in time. In the lunge the
back foot may not move 2 cm, and the three clips must still land when they are mixed bone by bone, as the engine does it.
