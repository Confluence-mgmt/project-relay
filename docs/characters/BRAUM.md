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
| Triangles, materials, texture | 23,907 of 25,000, 1 of 2, 2048 |
| Light upper body over dark legs | 1.56 times, at least 1.25. The body judged last had 1.21 and failed: worn bright edges on his legs. They are quiet now |
| Third blind judge | **7 at game size, 7 close up** (barely) |

After that verdict only three things changed: the stone shoulder is a hewn boulder instead of a box, the pale chips on his chest are gone, his legs are darker.

- **Bones:** the same names as Jinwoo's, and two more: `shield` on `hand_l` and `axe` on `hand_r`. Both turn on their own.

## His moves

Second blind judge: idle, blow 1, Sweep, shield, charge, wall 7, death 7 from the first round. Blow 2, run, stun and victory 6: those four were drawn again and
are not judged yet, neither are the effects.

Clips in `Tools/animation/braum/clips`. How to look at them and change them: `Tools/animation/braum/README.md`.

| Clip | Ticks | Lands | What you see |
|---|---:|---|---|
| `braum_idle` | 84, loops | | The shield is tipped back 35 degrees, so its blue face shows. A slow heave, the back foot stamps, the axe rolls in his fist |
| `braum_run` | 20, loops | | The hips drop on every step, the chest twists against them. Shield and axe follow a tick and a half late |
| `braum_basic_chop` | 27 | windup of the basic | Over his shoulder, a big step into it, straight down. The axe drags him on |
| `braum_basic_back` | 27 | windup of the basic | The shield opens like a door, wound up far on his left, a flat backhand that stops a full arm's length in front of him |
| `braum_q` | 26 | first tick of Sweep | From behind his right to far out on his left, on a pivoting back foot. The rules' whole arc is cut within a tick and a half |
| `braum_w` | 9 | shut on tick 3 | Sinks behind the shield until only the helm looks over it |
| `braum_w_hold`, `braum_w_walk` in 8 directions | 44 and 24, loop | | As long as the rules let him stand. The shield stays on the aim |
| `braum_w_hit`, `braum_w_down` | 10, 9 | | Driven back a hand's breadth. Down again |
| `braum_e` | 26 | goes, stops and is free as the rules say | Three ticks of crouch, then shield and stone shoulder lead. He throws himself back and skids to a stop |
| `braum_r` | 40 | the wall's tick | Slams the shield's foot into the ground, gets under it, heaves the wall up with his whole back |
| `braum_stun`, `braum_death`, `braum_victory` | 44 loops, 56, 72 | | The shield arm hangs, he stumbles one step to catch himself. Falls like a gate. Axe thrust high, two deep pumps, then he heaves for breath |

- **No hit tick is typed as a fact.** A clip says for which tick it was drawn, the rules say where it goes. Tests move the rules and the blows follow.
- **T-086:** its held W and its Rampart (`riseTick`) are read as soon as they are on main. A test feeds a kit of that shape to the reader.
- **Feet:** measured on every quarter tick with the ground he covers: 1.2 cm at most. Only the braking skid of the charge slides, on purpose.
- **Nothing goes through anything:** axe, shield and helm are measured against each other, inside each move and where one runs into the next.
- **W** is drawn for any length: `w`, then `w_hold` or `w_walk`, then `w_down`. A held shield of 60 ticks needs no new clip.
- **Film:** `film.py` draws him beside Jinwoo from the game camera, 60 pictures a second, with the name of each move. The last one is from round 2: `/home/claude/keep/braum-moves/braum-beside-jinwoo-round-2.mp4`, outside the repo.
- **Effects:** axe trail, the arc of Sweep, dust and scratches of the charge, seam and stone wall, the light of a block: `Tools/effects/braum/README.md`.
- **The shield is strapped to his arm:** where a pose asks for more than the arm can do, the shield follows the arm.
- **Not done:** the stepping version of the two blows (R98), and Unity.
