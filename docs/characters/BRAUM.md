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
| Triangles, materials, texture | 24,837 of 25,000, 1 of 2, 2048 |
| Game camera | 94 pixels tall in his stance (60 to 95), 83% of him differs from the ground |
| Light upper body over dark legs | 1.44 times, at least 1.25 |
| Second blind judge | Not asked yet |

- **Bones:** the same names as Jinwoo's, and two more: `shield` on `hand_l` and `axe` on `hand_r`. Both can turn on their own.
- **Poses in `show.py`:** `guard` is the idle to be, `axe` leads with the stone shoulder and shows Warrior, `brace` is W.
- **Known faults:** a dark speck on the back of each shin plate, where the calf touches it. Pale flecks where the back cloth meets the belt.
