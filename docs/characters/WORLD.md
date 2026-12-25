# Everything that is not a hero

Minions, gates, cores, the Smith and the three camps. Ticket T-135. Bodies: `Tools/characters/world/`. Moves: `Tools/animation/world/`.

**One idea:** the Smith forged them all. Old stone, iron and bronze with fire or crystal inside. Heroes are skin, hair and cloth, so they stand out by themselves.
Team parts are blue or red, and the **shape** says it too: blue is round, red is pointed. The Smith and the camps burn amber, which is nobody's colour.

## Where it stands (25 December 2026, paused by Michael)

The branch is `claude/T-135-world-models`, not merged, no pull request yet. **Next step: show the round 2 pictures to a new blind judge.** He must give 7 at game size.

The first blind judge gave, at game size and as one family with the heroes: melee 6/6, archers 6.5/6, the large ones 4.5/5, gates 6.5/5.5, cores 7/6, the Smith 6.5/5,
grey beasts 4.5/4.5, shell beasts 6/5, red beasts 6/5. His verdict was "change first". Nobody has judged the answer below yet: "done" means built and looked at by the builder.

| | What he asked for | State |
|---|---|---|
| 1 | "Heroes must outrank minions." Large ones 20% smaller, minions 20% less saturated and darker | **Partly.** Large ones 20% smaller, colour of all minions halved (0.232 to 0.119). Their middle is only 9% darker (0.330 to 0.301), their bright edges are not darker (0.544 to 0.559) |
| 2 | "A painted surface for Smith, gates and beasts": light upper edges, dark undersides, chips, materials told apart, no empty platform | **Done**, for minions and cores too (`skin.py`). Laid stones and runes on the platforms |
| 3 | The Smith's strike: "torso turned about 30 degrees, one leg forward, both hands on the hammer, a hot head; real fists and boots, a simpler and larger face" | **Done.** Open: up close the hot head is more pink than orange |
| 4 | "The damaged gate must be unmistakable" | **Done**: half a tower, a tilted dim crystal, a third of the ring gone, wide glowing cracks |
| 5 | "Red must survive red-green blindness." Each team's own wreckage. The stray white spike | **Built, not proven**: red is lighter, trimmed with bone, with larger horns, and the fallen red gate shows its spiked roof. Open: the fallen blue gate shows too little of its dome, and no picture has been put through a colour-blind filter |
| 6 | Grey beasts off the ground's colour, larger head and shoulders, tapered legs. Shell beasts: "no even honeycomb" | **Done.** Open: the light grey hound is close to the brightness of the road |

He also asked: a clear role for the large minion (**done**: it carries a battering ram), the melee pair apart (**done**, in the picture, at the distance of the rules), cores with an idea of
their own (**done**: the heart lies on an anvil and four hammers strike it), both cores whole and fallen and the hammer inside the frame (**done**).

Pictures, outside the repo: `/home/claude/keep/world/round2/`, 1 to 7. How to draw them again: `/home/claude/keep/world/files/`.

## What there is

| Thing | Triangles | Pictures | Reads from above by | Moves |
|---|---:|---:|---|---|
| Fighter | 2,500 to 3,000 | 512 | broad shoulders, blade and shield | wait, walk, attack, die |
| Archer | 2,500 to 2,800 | 512 | thin, hood and coat, a wide crossbow | wait, walk, attack, die |
| Ram | 2,100 | 512 | a tree trunk with an iron head on the back of a beast | wait, walk, attack, die |
| Gate, whole and damaged | 3,600 to 4,400 | 1024 | two towers, an arch, a floating crystal | idle, attack, fall |
| Core, whole and damaged | 4,400 to 6,300 | 1024 | a glowing heart on an anvil, four great hammers round it | idle, attack, fall |
| Smith | 6,900 | 1024 | a giant with two golden seals on his shoulders, a beard and a hot hammer | come, wait, strike, seal_1, seal_2, kneel, leave |
| Fang | 1,900 | 512 | pale hound with a ridge of spikes | wait, walk, attack, kneel, die |
| Shell | 3,100 | 512 | tortoise of broken, mossy slabs | wait, walk, attack, kneel, die |
| Ember | 2,000 | 512 | drake with a tall neck and a fan of flames | wait, walk, attack, kneel, die |

- **Broken** is the last picture of `fall`, with the fire out. `deliver.py` also writes it as a still.
- **Damaged** is meant for half health and less. That is a proposal, no rule says when.
- They do not fall over, they come apart: every piece flies, lands and lies flat. A minion's heap then sinks into the ground.

## Quieter than the heroes

Measured on one picture from the game camera, heroes and minions apart from the ground, 0 is black and 1 is white (`show.py` prints it):

| | Middle | Brightest tenth | Colour |
|---|---:|---:|---:|
| Braum and Jinwoo | 0.45 | 0.75 | 0.17 |
| Twelve minions | 0.30 | 0.56 | 0.12 |

## How they are made

- Every piece hangs on one bone, so nothing needs soft skin.
- `skin.py` paints each thing into three pictures: colour, glow, and metal (red) with roughness (green). Every point of the picture knows where on the body it lies, so strokes and cracks run on over the edges.
- The engine's plain lit material is enough. A broken gate or core uses the same pictures with the glow turned off.
- Ticks, speeds and reaches are read from the rules in C#. Change a number there and the blow moves with it.
- Feet on the ground go back exactly as fast as the body goes on: 4 m/s for minions, 3 m/s for camps.
- The Smith's hammer is placed first and both arms reach for it. He holds still from the lock of his aim until just before the blow.
- At the core the four hammers strike the heart on the tick its shot leaves.

## Commands

`python` is the one with Blender (`Tools/animation/setup.sh`).

    python Tools/characters/world/make.py out/                            # all bodies
    python Tools/characters/world/show.py out/ picture.png scene.json     # the game camera, with heroes beside them
    python Tools/animation/world/film.py out/ sheets/ ram-blue:attack     # moments of a move
    python3 Tools/animation/world/bones.py out/                           # after every change of a body, for the tests
    python Tools/animation/world/deliver.py out/ fbx/                     # one FBX and three pictures each, with all moves, then read back
    python3 -m unittest discover Tools/animation/world/tests              # no Blender

## Rights (R104)

Every shape, colour and move is our own, made by these scripts. Nothing was borrowed, so there is no licence to keep. No model files are in the repo.

## Not done

- The second look of a blind judge, and the open points in the table above.
- `deliver.py` was run and read back for the blue fighter, the hound, the Smith and the damaged red gate. The other fourteen have not been written yet.
- Not opened in Unity.
