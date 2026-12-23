# Braum

T-101. Scripts: `Tools/characters/braum`. Pictures and the finished files stay outside the repo.

## Who he is

A wall that walks. One idea carries the body: **his two sides are his two trees.**

| Side | Shows | How |
|---|---|---|
| Left, the shield | Vanguard | All plate: round shoulder, high neck guard, a square gate of a shield with a stone heart |
| Right, the axe | Warrior | A bare arm and a broad axe under a bull's head carved in stone. The stone shoulder is SPEC 36, the bull is why he charges |

- **Told from Jinwoo at once:** blue against red, pale steel and fur against black cloth and skin, a square against a man with fists.
- **Not a copy of the other Braum:** ours has a full copper beard, a helm, plate and an axe. No bald head, no lone moustache, no door with a face on it.
- The face keeps to what a helm and a beard leave open: eyes, a broken nose, cheekbones, an old scar through the left brow.

## Rights (R104)

| Thing | Maker | Licence, in the maker's words | In the repo |
|---|---|---|---|
| Free body, shape targets, weights | MakeHuman, fetched by `Tools/characters/setup.sh` | CC0, see `HOW.md` | No |
| [Bull Head](https://polyhaven.com/a/bull_head), used for the stone shoulder without its neck and stand | Tina, given to Poly Haven, which publishes only work of its staff or handed over by the artist | "Our assets are all licensed as CC0", [Poly Haven](https://polyhaven.com/license), read on 23 December 2026 | No, fetched by `Tools/characters/braum/setup.sh` |
| Armour, shield, axe, beard, fur, paint, poses | Ours | Ours | Scripts only |

Looked at and not used: Poly Haven's war hammer, mace and kite shield (thin and realistic, they vanish at 75 pixels), the free knights in
`docs/assets/FREE-HEROES.md` (another look, an account to download).

## Run it

    Tools/animation/setup.sh ; Tools/characters/setup.sh ; Tools/characters/braum/setup.sh       # once
    P="scripts/turn.sh --long <blender python> -I" ; T=Tools/characters/braum
    $P $T/make.py sculpt /tmp/braum-sculpt.pkl                        # half a minute
    $P $T/make.py game /tmp/braum-sculpt.pkl /tmp/braum               # game mesh, textures, FBX, 2 to 5 minutes
    POSE=guard $P $T/show.py /tmp/braum full /tmp/full.png 600 800 16  # guard, brace or axe. Views stand in the file
    BESIDE=<Jinwoo's folder> $P $T/show.py /tmp/braum game /tmp/game.png 480 300 32

## Where he stands, 23 December 2026: body only, no moves yet

| Gate | Result |
|---|---|
| Triangles, materials, texture | 24,548 of 25,000, 2, 2048 |
| Game camera | 86 pixels tall in his stance, 81% of him differs from the ground |
| Light upper body over dark legs | 1.27 times, at least 1.25 |
| Blind judge, 7 of 10 at game size and close up | **Not asked yet** |

- **Bones:** the same names as Jinwoo's, and two more: `shield` on `hand_l` and `axe` on `hand_r`. Both can turn on their own.
- **Poses in `show.py`:** `guard` is the idle to be and shows Vanguard, `axe` leads with the stone shoulder and shows Warrior, `brace` is W.
- **Known faults:** dark ragged shadow where the upper thigh plates cover the lower ones. Small round pieces such as the temple disc are
  angular very close up. The bull reads as a pale animal at game size and could be darker. From the axe side little of the bare arm shows.
