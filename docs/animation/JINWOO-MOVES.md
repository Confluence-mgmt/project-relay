# Jinwoo's moves

T-078, then T-093 after Michael's first look at the film and his first match, 23 December 2026. On his own body (T-075), with effects. Clips in `Tools/animation/clips`, effects in `Tools/effects`.
Films and sheets are outside the repo: `/home/claude/keep/jinwoo-moves/` (T-078) and `/home/claude/keep/jinwoo-ultimate/final.mp4` (T-093).

## What he does

| Clip | Ticks | Lands | What you see |
|---|---:|---|---|
| `jinwoo_idle` | 66, loops | | Both hands up in front of his face, weight from foot to foot, the hips travel far enough to be seen from the game camera |
| `jinwoo_run` | 19, loops | | Leans in, gauntlets swing wide |
| `jinwoo_basic_r` | 22 | 6 | A spear: coil, step in, straight right |
| `jinwoo_basic_l` | 22 | 6 | A sweep: opens to the left, wide hook |
| `jinwoo_basic_r_step`, `jinwoo_basic_l_step` | 22 | 6 | The same punches with two quick steps under them, 1.1 m in 6 ticks (T-090). Arms and chest are exactly those of the punch on the spot |
| `jinwoo_q` and 8 directions | 57 | 5, 14, 23, 32, 48 | Straight, hook, body, rising, long load, cross |
| `jinwoo_w` | 8 | block closed by 3 | Both forearms go straight from ready to shut in front of his face, like a boxer, never down first |
| `jinwoo_w_hold` | 40, loops | | Behind the block, breathing |
| `jinwoo_w_walk` in 8 directions | 22, loops | | The block stays shut and on the aim, the legs walk ahead, sideways or backwards |
| `jinwoo_w_hit` | 9 | on each confirmed parry | A short shake, the block stays shut |
| `jinwoo_w_down` | 8 | | Arms down into the guard |
| `jinwoo_e` | 18 | moves 0 to 6 | A low arrow, fists behind, brakes into a loaded stance |
| `jinwoo_r` | 24 | off the ground 3, heel down and dragon off 12, free 24 | Two frames of coil, a high leap with a forward flip, one leg straight up like an axe on 8 to 10, the heel splits the ground |
| `jinwoo_stun` | 40, loops | | Head and arms hang, no guard |
| `jinwoo_death` | 48, holds the end | | Thrown back, knees, one look up, falls |
| `jinwoo_victory` | 70, holds the end | | Gauntlets together once, then one fist to the sky |

All files pass the checks. The tests read these numbers from `JinwooKit.cs`, so changing one turns them red: the basic's range and windup, every tick and range
of Q and the angle of its cross, W's angle and buff, E's dash, the dragon's speed. The dragon is drawn as wide as the shot is. Not checked:
damage, cooldowns, charges, the angle of Q's first four blows, and the metres of R's slide and flight.

Two numbers are ahead of the rules file until T-092 is in: the block is drawn for 75 ticks (R101) and Dragon Kick strikes on 12 (R108). The rules file still
says 6 and 27. The test of the kick against that file is skipped, with that reason, and starts by itself once the file changes.

## In Unity (T-088)

- The game does not import the FBX files. `python3 Tools/unity/bake.py moves` writes every pose of every clip into `moves.bytes`, and `body` writes his skin
  into `body.bytes`. The game puts the bones where they belong itself. Run it after a change of a clip, a test goes red when it was forgotten.
- Skirt and sash are now inside the clips (`relay_anim/cloth.py`). No spring bones needed. In a blend they simply blend.
- W is whole body: `w`, then `w_hold` or `w_walk`, then `w_down`. He turns to the cursor on the first tick and stays turned until it ends (R109). `w_walk` is
  a 2D blend of its eight directions by where he walks, seen from the aim, like Q. `w_hit` is an additive layer for the arms and chest.
- Q uses the 2D blend of its eight directions. Everything else is whole body.
- E and R stay in place, the simulation moves him. R's height and turn are on the pelvis in the clip.
- R carries three marks: `rise` 3, `strike` 12, `free` 24. The game reads the ticks of the kit and plays the clip, its fire and its dragon slower or faster
  between the marks (`MoveClips.ToClip`, the sum of `clip.fit`). So he strikes when the rules strike: on 27 until T-092 is in, on 12 after it. More than two
  ticks off looks slow: draw it again.
- The dragon is modelled for a shot 2.5 m wide (`wide` in `jinwoo.toml`) and drawn as large as the shot of the kit is: 2 m wide with T-092.
- `w_walk` is drawn for 3 m/s. The game plays it by the metres he really walks, 2.75 m/s with T-092.
- He may walk from tick 24. Blend out of R over 4 ticks.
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
| Michael | Idle not cool. W must be a boxer's block that holds. R horrible: the wind up, the kick, the dragon. Punches, Q, E, death are fine | T-093. Two directions for R were shown first, a third took the body of one and the dragon of the other |
| 6 | The film never drew R's leap: it left out the height, so he turned on the ground. Kick read as a hop | Leap and flip drawn. A sculpted dragon instead of a flame with eyes |
| 7 | No clear picture at the top. The dragon was all head. Weight shift too small to see. Every parry flashed the same | Axe leg held. Longer dragon. Wider sway. The second and later flashes half size |
| 8 | Michael's match: R takes far too long. 27 ticks to the shot | 12 ticks. The coil is two frames, the flip five, the heel falls in two. The dragon wakes on the press |

## What the tests hold

`Tools/effects/tests` compare the pictures with `JinwooKit.cs`: the fan is 80 degrees and 3.2 metres, no blow is drawn further than it hits, the guard arc
is 120 degrees, the dragon is as fast as the shot and not wider, trails and dragon are gone in time. The block is shut within 3 ticks and stays on the aim to
every side he walks. The legs under a punch step, the punch itself does not change. The clips of a blend must still stand still when they are mixed bone by
bone, as the engine does it. Dragon Kick is up before the strike and down on it, also when the rules move the ticks a little.
