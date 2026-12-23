# Kite

T-108. Scripts: `Tools/characters/kite`. Pictures and the finished files stay outside the repo: `/home/claude/keep/kite`.

## Who she is

The red kite, the bird she is named after.

| Sign | Shows |
|---|---|
| Mantle of seven great saffron feathers on the bow shoulder only | The asymmetrical short cape of SPEC 36. From above it says at once which side the bow is on |
| A wide cape of feather rows, deep rust above and saffron below, that ends in a fork | A kite's tail. It is the one large shape behind her, and it opens when she moves |
| Dark stroke under each amber eye | What falcons have against the glare |
| Tall recurved bow of pale horn with a wing on each limb | Her weapon is the brightest and longest shape on her |

- **Told from the others at once:** saffron and ivory over plum. Jinwoo is red on black, Braum blue on steel. Lean and upright with a long tail of hair, beside a man of fists and a square.
- 1.81 m, Jinwoo has 1.92. Head, hands and boots are about a fifth larger than life and the bow twice as thick, because our camera looks from above.
- Deep copper hair in carved locks, a determined face with heavy brows.

**Her two trees, planned on the body:**

- **Hunter:** three empty rings hang from the belt on her left hip. Each head she has taken fills one.
- **Longbow:** the gold tips of the bow are where longer limbs would go on, with a third blade on each wing.

## The bow really bends

Bones `bow`, `bow_up1`, `bow_up2`, `bow_lo1`, `bow_lo2`, `string_up`, `string_lo` and `arrow`. They only turn and never move or grow, because the game keeps nothing else of a clip.
`rig.py` works them out from one number, how far the string is pulled: the string keeps its length, so the limbs must give way until both halves reach her fingers. Both arms are solved
from the bow: say where the bow hand is and where the arrow points, and the rest follows. The arrow lies on her hand and points past the bow.

Her hair is carved, not made of cards. So it is part of the one mesh and hangs on its own bones (`hair_1` to `hair_3`): it swings without any change to the exporter.

For the moves: the game hides the arrow after the shot. All its corners hang on the bone `arrow` alone.

## Rights (R104)

| Thing | Maker | Licence | In the repo |
|---|---|---|---|
| Free body, shape targets, weights | MakeHuman, fetched by `Tools/characters/setup.sh` | CC0. The makers' own words are in [IN-THE-REPO.md](../assets/IN-THE-REPO.md) | No |
| Clothes, feathers, bow, hair, paint, face, poses | Ours | Ours | Scripts only |

No other source was used.

## Run it

    Tools/animation/setup.sh ; Tools/characters/setup.sh                          # once
    P="scripts/turn.sh --long <blender python> -I" ; K=Tools/characters/kite
    $P $K/make.py sculpt /tmp/kite-sculpt.pkl                                     # some seconds
    $P $K/make.py game /tmp/kite-sculpt.pkl /tmp/kite                             # game mesh, textures, FBX, 1 to 2 minutes
    POSE=draw $P $K/show.py /tmp/kite bow /tmp/draw.png                           # ready, draw, vault or rest. Views stand in the file
    BESIDE=<Jinwoo's folder> $P $K/show.py /tmp/kite game /tmp/game.png 480 300 32
    python3 Tools/characters/factory/gates.py /tmp/kite                           # needs game.png and maskgame.png in the folder

## Gates

All 13 pass: 24,582 triangles, 1 material, 2048 texture, 4 bones on a point, upper body 1.29 times lighter than the legs, 90 pixels tall from the game camera,
96% of her differs clearly from the ground.
Bend test: the vault, legs folded under her. No tears seen at shoulder, hip or knee.

## The rounds

| Round | What was worst | What changed |
|---|---|---|
| 1 | 1.97 m tall, toes in the boots, collar loose, chest strap tied to her arm | Scaled, real boots, collar and strap laid on the body |
| 2 | String arm behind her back, tunic open at neck and side, feathers like sausages, violet boots, no arrow | New stance, tunic closed, flat feathers, greaves, a cowl, the arrow |
| 3 | String arm through her body, cowl like a lifebuoy | Bow further out, folds in the cloth |
| 4 | Two gates red: legs too bright and busy. The quietest of the three from above | Calm shins, brighter mantle, 6 cm taller |
| Judge 1 | 5.5 close up, 4.5 at game size: "smallest and weakest of the three; head, scarf and shoulder merge into a brown lump" | |
| 5 | The view from above | A full draw with the chest open. Head, hands, boots, bow larger. Seven great feathers instead of 27 small ones. Copper hair. The cape spreads |
| 6 | Hair in the colour of the feathers, cloth broken over the belly, eyes that stare | Deeper copper, corset with thick edges, arm cut into planes, feathers with quill and barbs, heavy brows, bold paint |
| 7 | The tan corset read as a bare belly. Bright straps on the shins | Plum leather. Shins calmer |
| Judge 2 | 5 close up, 6 at game size: "a huge step up". Hair, scarf, shoulder and cape are one patch, the draw does not show, feathers sink into the cape | |
| 8 | The same three things | Scarf and upper cape in rust, pale gold shoulder, copper only in the hair. String and arrow 2.4 times as thick, an ivory glove on the raised arm that draws, hair blown to the other side. The string meets at three hooked fingers. The back of the cape is one surface with the rows carved out of it, so nothing can sink in. Half the groove depth in the hair, front locks a third shorter, a third turn of the scarf closes the neck |

## Score

| Blind judge | Close up | Game size |
|---|---:|---:|
| Round 1 | 5.5 | 4.5 |
| Round 2 | 5 | 6 |

The bar is 7 for both. The third verdict stands here when it is given.
