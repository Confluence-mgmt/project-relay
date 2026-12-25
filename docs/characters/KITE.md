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
    $P $K/make.py sculpt /tmp/kite-sculpt.pkl                                     # some seconds. The name must begin with kite-: it brings her face paint
    $P $K/make.py game /tmp/kite-sculpt.pkl /tmp/kite                             # game mesh, textures, FBX, 1 to 2 minutes
    POSE=draw $P $K/show.py /tmp/kite bow /tmp/draw.png                           # ready, draw, vault or rest. Views stand in the file
    BESIDE=<Jinwoo's folder> $P $K/show.py /tmp/kite game /tmp/game.png 480 300 32
    python3 Tools/characters/factory/gates.py /tmp/kite                           # needs game.png and maskgame.png in the folder

## Gates

All 13 pass: 24,943 triangles, 1 material, 2048 texture, 4 bones on a point, upper body 1.28 times lighter than the legs, 89 pixels tall from the game camera,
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
| Judge 3 | 5.5 close up, 7 at game size: she passes. "The cape back is now one of her best parts", the draw reads at once | |
| 9 | Drawing arm looks bare, right shoulder a ball pinched off the arm, hair in thick pieces | A tan leather glove with cuff, seams and creases. Shoulder in one shape. Every thick lock split into two or three thin ones. Not judged again |
| 10 | Seen in her own film: tan glove and skin are one colour, legs as light as the ground | Glove in dark brown leather, darker legs. Not judged yet |

## Score

| Blind judge | Close up | Game size |
|---|---:|---:|
| Round 1 | 5.5 | 4.5 |
| Round 2 | 5 | 6 |
| Round 3 | 5.5 | 7 |

The bar was 7 for both. Close up she misses it. The orchestrator let her go on to her moves: details come in the polish phase. Still open from the judge: the string
crosses her face, skin, boots, the feathers on the bow.

## Her moves

Clips in `Tools/animation/kite/clips`. How to look at them and change them: `Tools/animation/kite/README.md`. No blind judge has seen them yet.

| Clip | Ticks | Lands | What you see |
|---|---:|---|---|
| `kite_idle` | 88, loops | | Arrow on the string, chest open, cape and hair in the wind. Weight from foot to foot, she looks left and right |
| `kite_run` | 18, loops | | Quick long steps, body thrown forward, the bow low at her left |
| `kite_shot` | 23 | windup of the basic | Up and drawn in four ticks, a breath, let go. The string hand flies back, goes to the quiver and lays the next arrow on |
| `kite_shot_walk` in 8 directions | 23 | same | The same arms on running legs. The rules let her walk from the tick after the shot |
| `kite_q` Thread | 25 | release tick | Drops into a long low stance, the bow almost flat |
| `kite_w` Turn | 22 at a spin of 15 | spins as long as the rules block | One full spin just above the ground, cape and hair flying round her |
| `kite_w_walk` in 8 directions | same | same | The same spin through a run. The rules let her walk at full speed in it |
| `kite_e` Vault | 22 | lands as the rules say | Off on the first tick, legs folded, down low on the left foot with the arrow up |
| `kite_r` Rail | 46 | release tick | Plants her feet, lifts the bow to the sky, brings it down drawn, aims, and the shot throws her open |
| `kite_stun`, `kite_death`, `kite_victory` | 44 loops, 54, 84 | | Everything hangs. Struck back, knees, down on her side. Bow arm to the sky, then calm |

- **No hit tick is typed as a fact.** A clip says for which tick it was drawn, the rules say where it goes. Tests move the rules and the moves follow.
- **Turn** is drawn for 15 ticks, as T-105 makes it. While the rules still block for 6 it is shorter by itself.
- **Feet:** measured on every quarter tick with the ground she covers: 1.3 cm at most.
- **Nothing goes through anything:** bow, arrow, arms, head and body are measured against each other, inside each move and where one runs into the next. Cape and hair are kept out of her body as they swing.
- **Her shots** (`shots.py`, for the film only): jade light and saffron feathers, painted from numbers. Thread leaves its line in the air, Rail shows its lane first, as wide and as long as the rules hit.
- **The ring of Turn** ends with the first hit, because that hit uses the guard up (T-105). The spin goes on.
- **For Unity:** hide the arrow through the bone `arrow`. The exporter must do without a `hair` mesh, hers is part of the body. Not done yet.

## Where it stands, 25 December 2026 (the project pauses here)

**Done:** the body, all moves with their tests, a marking for her shots, the pictures and the film for a blind judge:

- `/home/claude/keep/kite/BLIND-2`: close up, turnaround, beside Jinwoo and Braum at true size and twice as large.
- `/home/claude/keep/kite-moves/kite-beside-jinwoo-and-braum.mp4`: run, basic shot, Q, W standing and running, E, R, stun, victory, death, from the game camera. Drawn with the 15 ticks of T-105.
- `/home/claude/keep/kite`: her sculpt and her finished files.

**Open:**

1. The blind judge has not seen body round 10 nor any move. The bar is 7 of 10 at game size and 7 close up. Close up she had 5.5.
2. Her effects in the game itself, as `Tools/effects/braum` has for him. `shots.py` is only for the film.
3. Bringing her into Unity.
4. When T-105 is merged, `[limits]` in `clips/kite_w_walk.toml` can go: it is only there for the old spin of 6 ticks.

**Next step:** show the pictures and the film to a judge who has not seen her, then repair what he names first.
