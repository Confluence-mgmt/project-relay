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
