# Braum

T-101. Scripts: `Tools/characters/braum`. Pictures and the finished files stay outside the repo.

## Who he is

A wall that walks. One idea carries the body: **his two sides are his two trees.**

| Side | Shows | How |
|---|---|---|
| Left, the shield | Vanguard | All plate, a shoulder of blue enamel, a square gate of a shield beaten into courses of stone |
| Right, the axe | Warrior | A bare arm and a great broad axe under one block of carved stone with his mark (the stone shoulder of SPEC 36) |

- **The eye goes to his head:** the brightest steel, a broad bronze crest and a blazing beard. Dark fur and darker plate lie round it.
- **His mark** is a gate: three bars under an arch. It is on the stone shoulder, the shield, the breastplate, the belt and the cloth.
- **Told from Jinwoo at once:** blue, steel and orange against red, black and skin, a square against a man with fists.
- **Not a copy of the other Braum:** ours has a full beard, a helm, plate and an axe. No bald head, no lone moustache, no door with a face on it.

## What the first judge said, and what we did

6 close up and 5.5 at game size. The bull's head on his shoulder stole the focus, and is gone.

| Fault | Answer |
|---|---|
| Head lost | Head and beard 18% bigger, shoulders darker, helm open wider so that light reaches the face |
| Cloudy metal | Light painted from top to bottom of every plate, little mirror, no soot |
| Wobbly trim, faceted outlines | Every plate brings its own light version made from the same rule. Trims are straight bars with a bevel |
| Plastic braids, two kinds of hair | One method for beard, brows and fur: carved locks, dark at the root, bright at the tip |
| Small hands, feet and axe | Fists 22% and boots 20% bigger, square toes, tapered shins, axe blade twice the area |

## Rights (R104)

| Thing | Maker | Licence | In the repo |
|---|---|---|---|
| Free body, shape targets, weights | MakeHuman, fetched by `Tools/characters/setup.sh` | CC0, see `HOW.md` | No |
| Everything else on him | Ours | Ours | Scripts only |

Looked at and not used: Poly Haven's bull head (CC0, used in the first version), war hammer, mace and kite shield, and the free knights in
`docs/assets/FREE-HEROES.md`.

## Run it

    Tools/animation/setup.sh ; Tools/characters/setup.sh             # once
    P="scripts/turn.sh --long <blender python> -I" ; T=Tools/characters/braum
    $P $T/make.py sculpt /tmp/braum-sculpt.pkl                        # half a minute
    $P $T/make.py game /tmp/braum-sculpt.pkl /tmp/braum               # game mesh, textures, FBX, 2 to 5 minutes
    POSE=guard $P $T/show.py /tmp/braum full /tmp/full.png 600 800 16  # guard, brace or axe. Views stand in the file
    BESIDE=<Jinwoo's folder> $P $T/show.py /tmp/braum game /tmp/game.png 480 300 32

`look.py` holds his colours, `face.py` his face, `smithy.py` the tools every plate, bar and lock is made with. Kite and the Smith can use them.

## Numbers, 23 December 2026

| Gate | Result |
|---|---|
| Triangles, materials, texture | 23,583 of 25,000, 1 of 2, 2048 |
| Second blind judge, on the body before the last rebuild | **7 at game size** (readability 7.5), 5.5 close up: steel, stone and cloth read as plastic |
| The last rebuild | Steel with hard lights and worn bevels, matte chipped stone, tufted fur, a beard of crossing clumps, hands of plate, shins with a calf. Not judged since |

- **Close up is under the bar of 7 on paper.** The game view counts first (R103), so the moves came next.
- **Bones:** the same names as Jinwoo's, and two more: `shield` on `hand_l` and `axe` on `hand_r`. Both turn on their own.

## His moves

Clips in `Tools/animation/braum/clips`. How to look at them and change them: `Tools/animation/braum/README.md`.

| Clip | Ticks | Lands | What you see |
|---|---:|---|---|
| `braum_idle` | 80, loops | | Low behind the shield, breathes, rolls the axe once in his fist |
| `braum_run` | 20, loops | | Two heavy steps, the axe trails low and wide |
| `braum_basic_chop` | 27 | windup of the basic | The axe over his shoulder, straight down, his back goes into it |
| `braum_basic_back` | 27 | windup of the basic | Wound up over the shield, a flat backhand with the hammer side |
| `braum_q` | 24 | first tick of Sweep | From far behind his right past his left. The rules' whole arc is cut within a tick and a half |
| `braum_w` | 9 | shut by half the block window | Sinks behind the shield until only the helm looks over it |
| `braum_w_hold`, `braum_w_walk` in 8 directions | 44 and 24, loop | | As long as the rules let him stand. The shield stays on the aim |
| `braum_w_hit`, `braum_w_down` | 10, 9 | | Driven back a hand's breadth. Down again |
| `braum_e` | 26 | goes, stops and is free as the rules say | The stone shoulder first, shield and axe behind |
| `braum_r` | 36 | the wall's tick | Out of the held shield: heaves it over his head and drives its foot into the ground |
| `braum_stun`, `braum_death`, `braum_victory` | 44 loops, 56, 78 | | Shield hangs. Falls like a gate, over his shield. Beats the axe on the shield twice, then holds it up |

- **No hit tick is typed as a fact.** A clip says for which tick it was drawn, the rules say where it goes. Tests move the rules and the blows follow.
- **Rampart** is not in the kit yet (T-086): its 0.55 seconds come from the spec. When T-086 adds it, `motion.py` looks for `releaseTick` or `firstTick` in `r:`.
- **W** is drawn for any length: `w`, then `w_hold` or `w_walk`, then `w_down`. A held shield of 60 ticks needs no new clip.
- **Film:** `film.py` draws him beside Jinwoo from the game camera. The last one is in `/home/claude/keep/braum-moves`, outside the repo.
- **Not done:** effects, the stepping version of the two blows (R98), and Unity.
