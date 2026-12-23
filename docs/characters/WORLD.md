# Everything that is not a hero

Minions, gates, cores, the Smith and the three camps. Ticket T-135. Bodies: `Tools/characters/world/`. Moves: `Tools/animation/world/`.

**One idea:** the Smith forged them all. Old stone, iron and bronze with fire or crystal inside. Heroes are skin, hair and cloth, so they stand out by themselves.
Team parts are blue or red, and the **shape** says it too: blue is round, red is pointed. The Smith and the camps burn amber, which is nobody's colour.

## What there is

| Thing | Triangles | Reads from above by | Moves |
|---|---:|---|---|
| Fighter | 2,500 to 3,000 | broad shoulders, blade and shield | wait, walk, attack, die |
| Archer | 2,500 to 2,800 | thin, hood and coat, a wide bow | wait, walk, attack, die |
| Ram | 2,800 | four legs, big horns, a furnace in its back | wait, walk, attack, die |
| Gate, whole and damaged | 3,700 to 4,700 | two pylons, an arch, a floating crystal | idle, attack, fall |
| Core, whole and damaged | 5,900 to 6,500 | a great crystal in six claws | idle, attack, fall |
| Smith | 5,300 | a giant with two golden seals on his shoulders | come, wait, strike, seal_1, seal_2, kneel, leave |
| Fang | 1,500 | hound with a ridge of spikes | wait, walk, attack, kneel, die |
| Shell | 3,100 | tortoise of six-sided rocks | wait, walk, attack, kneel, die |
| Ember | 1,700 | drake with a tall neck and a fan of flames | wait, walk, attack, kneel, die |

- **Broken** is the last picture of `fall`, with the fire out. `deliver.py` also writes it as a still.
- **Damaged** is meant for half health and less. That is a proposal, no rule says when.
- They do not fall over, they come apart: every piece flies, lands and lies flat. A minion's heap then sinks into the ground.

## Quieter than the heroes

Measured on one picture from the game camera, heroes and minions apart from the ground, 0 is black and 1 is white (`show.py` prints it):

| | Middle | Brightest tenth |
|---|---:|---:|
| Braum and Jinwoo | 0.45 | 0.75 |
| Twelve minions | 0.33 | 0.54 |

## How they are made

- Every piece hangs on one bone, so nothing needs soft skin.
- No pictures at all. The colours sit on the corners of the faces, with light and dirt painted in. **All of them share one material**, so thirty minions are cheap.
- The engine's shader needs: base colour from the corner colour, glow from its alpha, and from `uv` the metal (x) and the roughness (y).
- Ticks, speeds and reaches are read from the rules in C#. Change a number there and the blow moves with it.
- Feet on the ground go back exactly as fast as the body goes on: 4 m/s for minions, 3 m/s for camps.
- The Smith holds still from the lock of his aim until just before the blow.

## Commands

`python` is the one with Blender (`Tools/animation/setup.sh`).

    python Tools/characters/world/make.py out/                            # all bodies
    python Tools/characters/world/show.py out/ picture.png scene.json     # the game camera, with heroes beside them
    python Tools/animation/world/film.py out/ sheets/ ram-blue:attack     # moments of a move
    python3 Tools/animation/world/bones.py out/                           # after every change of a body, for the tests
    python Tools/animation/world/deliver.py out/ fbx/                     # one FBX each, with all moves, then read back
    python3 -m unittest discover Tools/animation/world/tests              # no Blender

## Rights (R104)

Every shape, colour and move is our own, made by these scripts. Nothing was borrowed, so there is no licence to keep. No model files are in the repo.

## Not done

- No blind judge has scored them yet. The ticket asks for 7 at game size.
- Not opened in Unity. The shader for the one material does not exist there yet.
