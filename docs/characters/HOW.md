# How we make a hero

Written 22 December 2026 (T-058). Scripts: `Tools/characters`. Pictures stay outside the repo: `/tmp/character-factory/BEST/`.
For Michael in three lines: the free way works and Jinwoo now fits the map. From the game camera he reads clearly. Very close
up, hair and cloth are still behind the best bought heroes. The section "Can we beat the paid road?" says when to pay.

## What the best do

**Studios.** The order is the same in every source we could read: shape, sculpt, clean game mesh, bake, paint, then check in the game.

| Rule | Source | Our gate |
|---|---|---|
| Outline first. It must show who he is and where he faces | [Valve, Dota 2 character guide](https://help.steampowered.com/en/faqs/view/0688-7692-4D5A-1935) | A person looks at true size |
| Dark feet, light head. More contrast above than below | same | `gates.py`: 1.25 times lighter, more contrast |
| No pure black or white. Strong colour only in small places | same | `gates.py`: under 2%, under 25% |
| Areas of rest beside areas of detail. The game view counts more than the close-up | same | A person looks |
| Work in the order sculpt, retopology, unwrap, bake, paint | [Sketchfab spotlight, High Noon Senna](https://sketchfab.com/blogs/community/art-spotlight-high-noon-senna) | One script per step |
| Hollows shift in hue, not only darker | [80.lv, Bard](https://80.lv/articles/woodland-spirits-reimagining-bard-from-league-of-legends) | `paint.py` ramps |
| Baked hollows, height gradient, edge light, then hand paint | [80.lv, stylised character](https://80.lv/articles/001agt-stylized-character-art-workflow-from-blockout-to-render) | `paint.py` |
| Light is partly painted into the colour | [80.lv, Arcane look](https://80.lv/articles/creating-a-game-ready-character-with-an-arcane-aesthetic) | `paint.py` |
| Bake pieces apart from each other | 80.lv, stylised character, above | `gamemesh.py` moves them apart |

**Agent builders.** What we found, good and bad:

- [character-factory-skills](https://github.com/luccacerfz/character-factory-skills) (MIT): brief, picture, Tripo, Blender, Unity.
  Every stage has a number to pass, and critics that did not build it. The scripts it drives are private, and the page shows no result pictures.
- [Base body retopology diary](https://terryl.in/en/blog/ai-3d-base-body-retopo): six rounds, scores 5.4 to 9.5. Automatic reduction
  destroyed fingers and ears. We hit the same wall: it destroyed our mouth.
- [Lauder issue 142](https://github.com/RonildoBraga/lauder/issues/142): a head passed 62 technical tests and still looked wrong.
  Gates on numbers do not prove beauty. Somebody has to look.
- [BlenderGym](https://arxiv.org/html/2504.01786v1): agents were about 3.5 to 5 times worse than people at editing shapes.
  [BlenderWorld](https://arxiv.org/pdf/2610.23986): characters are among the hardest things for agents. So: start from a good human-made body.
- [EL4CTEO](https://github.com/EL4CTEO/blender-skills) and [arjun988](https://github.com/arjun988/blender-skills) skills (MIT), and
  [rotembab](https://github.com/rotembab/claude-blender-integration) (MIT): useful checklists, no character results shown. Nothing was installed or copied.

## The roads

| Road | Cost | May we sell it? | Steam AI notice | Result |
|---|---|---|---|---|
| A. Sculpt from nothing by script | 0 | Yes | Yes | Not tried alone. The research above says agents are weak here |
| **B. Free body, our own clothes, hair, gauntlets, paint** | **0** | **Yes. Body is CC0** | **Yes, see below** | **Chosen. Made and shown** |
| B2. Same on the Quaternius body (T-057) | 0 | Yes, CC0 | Yes | Tried in T-057: plain up close |
| C1. TRELLIS.2 on Michael's PC | 0 | Model is MIT. A helper model has [Meta's own licence](https://ai.meta.com/resources/models-and-libraries/dinov3-license), to be read first | Yes | Not tried, no graphics card here |
| C2. Tripo, paid | [15.90 to 19.90 a month](https://tripo3d.ai/pricing) | Paid plans yes. Free plan no: its pages disagree | Yes | Not tried, needs an account |
| C3. Meshy | [20 a month](https://www.3daistudio.com/3d-generator-ai-comparison-alternatives-guide/ai-3d-generator-pricing-compared) | Paid yes. [Free: CC BY 4.0, name them](https://docs.meshy.ai/webapp/pricing) | Yes | Not tried |
| C4. Rodin | 30 a month (same comparison) | Not confirmed | Yes | Not tried |
| C5. Hunyuan3D, open model | 0 | **No.** [Its licence](https://gitserver.onethingai.com/ai-models/Hunyuan3D-2.1/raw/branch/main/LICENSE) leaves out the EU, the UK and South Korea, results included | Yes | Out |
| D. B, with a head or cloth from C1 or C2 | 0 to 20 a month | As above | Yes | Best next step if close-ups must be better |
| E. Six from Raiga's artist | 139.80 (T-057) | Yes, terms to settle | Only if made with AI. The two shops disagree | Not opened |
| F. A human artist for the head and hair | No honest price found | Yes, by contract | No, for his part | Surest road to a star face |

What reviewers say about C: [hands and faces need manual rework, 1 to 2 hours for a hero](https://techonplay.com/tripo-ai-review/).
[ComfyUI's makers](https://blog.comfy.org/p/trellis2-and-pixal3d-are-now-native) say paid tools still beat TRELLIS.2.

**Steam.** [Valve's form](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) asks about AI-made content that ships and
that players see. Tools that only save time are not its focus. An AI wrote the scripts that shape and paint Jinwoo, so we read this
as "yes, tell them", also for road B. Repainting by hand does not clearly remove that. Only E (if really made without AI) and F avoid it.
This is Michael's decision, and Valve has the last word.

## The process and its gates

| Step | Script | Gate that can fail |
|---|---|---|
| 1. Brief from SPEC and the compass pictures | - | Michael: mood yes, copy no |
| 2. Body: free base plus shape targets | `heroes/jinwoo.py`, `factory/human.py` | Plain view from three sides: mass and face right before any clothes |
| 3. Sculpt: clothes cut from the body, hair cards, gauntlets | `heroes/jinwoo.py`, `factory/shapes.py` | Each round names the three worst faults |
| 4. Paint from form, then the face by hand rules | `factory/paint.py`, `heroes/jinwoo_face.py` | Value rules in `gates.py` |
| 5. Game mesh, unwrap, bake, bones, FBX | `factory/gamemesh.py` | 25,000 triangles, 2 materials, 2048, 4 bones a point |
| 6. In the surroundings, true size and close | `factory/show.py`, `scene.py` | 60 to 95 pixels, 55% differs from the ground |
| 7. Bend test: the last punch of Q | `POSE=cross show.py` | No tears at shoulder, hip and knee |
| 8. Blind judge who did not make him | two sheets | Not below the bought heroes at game size |
| 9. Unity: import, one shader, far version at 12,000 | not done | On Michael's PC |

Lessons that cost us time:
- Never reduce a face automatically. Use the free body's own clean faces. Tubes such as hair and collars bring their own light version.
- Judge the game mesh, never the sculpt. The sculpt looked fine while the game file had no mouth.
- A face needs two tools: soft brushes that push planes into the mesh, set from the head's own landmarks, and paint drawn straight
  on the texture by place in space (`texels` in `gamemesh.py`). Points on the mesh are too coarse for brow hairs and lids.
- Check every landmark with a number. Ours for the mouth was 4 centimetres off and painted the lips on the nose.
- Skin wants few and soft colour zones. Dark hollows round the eyes made him ugly.
- Hair: flat cards with a strand texture. Carved tubes looked like rope up close, and the cards cost fewer triangles.
- Body mass changes more at 75 pixels than any detail. Do it first.
- One joined object bakes in seconds. Two hundred separate ones took seven minutes.

## Run it

    Tools/animation/setup.sh ; Tools/characters/setup.sh                 # once
    P="scripts/turn.sh --long <blender python> -I" ; T=Tools/characters/factory
    $P $T/build.py jinwoo /tmp/jinwoo-sculpt.pkl                                     # sculpt, about 20 seconds
    $P $T/gamemesh.py /tmp/jinwoo-sculpt.pkl /tmp/jinwoo                             # game mesh, textures, FBX, 2 to 3 minutes
    $P $T/show.py /tmp/jinwoo full /tmp/jinwoo/full.png 600 800 28       # full, bust, head, back, game
    $P $T/show.py /tmp/jinwoo game /tmp/jinwoo/game.png 480 300 40 ; $P $T/show.py /tmp/jinwoo maskgame /tmp/jinwoo/maskgame.png 480 300 1
    python3 $T/gates.py /tmp/jinwoo

The part of the file name before the dash tells `gamemesh.py` which hero paints his own skin. A new hero is a new file in `heroes/`. Paint, cutting, baking, surroundings and gates stay the same.

A hero may move the triangles (`factory/budget.py`): `paint.BUDGET = {"other": 4250}` for a group, `paint.MORE = {"bow": 1.6}` for a piece inside its group.
Set both before `gamemesh.py` starts: a hero's own `make.py` imports the file that sets them first. `MORE` does nothing for `skin`: the body always gets its group's whole number.

Part names `gamemesh.py` treats specially, so give a new hero's parts these names or leave them out:

| Name | What it does |
|---|---|
| `lock` | A hair card. Kept out of the bake and the triangle budget, goes into the second mesh with `hair.png` |
| `skin` | The body. Cut away under cloth, gets the head's own texture space and the hero's own skin paint |
| `gi`, `trousers`, and names that start with `sash_` | Cloth that covers skin: what lies under them is removed. `trousers` also gets less texture |
| starts with `tail` or `skirt` | Hanging cloth. Counts as crimson or gi in the budget, never as metal |
| starts with `eye` or `brow` | About twice the texture, because the eye goes there |
| `scalp` | Less texture, hair lies over it |

## Score

A blind judge from outside gave the T-058 version 6.5 at game size and 5 close up, with 4 for the face. T-075 answered that in two
rounds. Michael then called him acceptable to move forward with, so no second verdict was asked for this table: how he moves matters more
(T-078). The right column is the maker's own strict view, 10 being the best bought hero:

| | T-058 | T-075 | What changed, what is still weak |
|---|---:|---:|---|
| Face | 4 (judge) | 7.5 | Real planes, open eyes, painted lids and lips, brows of single hairs, a frown. Skin has no pores |
| Hair | 5 (judge) | 7 | Big clumps, soft hairline, black with a shine. Some broad cards end too bluntly |
| Pose and shoulders | 4 (judge) | 7.5 | Low fighting stance, muscle planes, a cuff in the gauntlet |
| Clothing and materials | 6 (judge) | 7 | Cloth, leather and metal shine differently, worn edges. Folds are still simple |
| Gauntlets | - | 7 | Kept. The inside of the raised fist is plain brown blocks |

No picture was made in Unity yet.

## Can we beat the paid road?

- **At game size: yes, we think so.** He has his own outline, fits the map's light, is inside the budget, and every right is ours.
  The paid six have 52,000 to 113,000 triangles, several are dark, and all would need cutting down and new weapons.
- **Close up: nearer, not equal.** After T-075 the face holds up in the hero picker. Raiga's cloth and skin detail are still richer.
- **Time:** the first hero took about four hours by the clock, from the first script to the last picture. That includes building the
  tools and long waits for the shared machine. The full redesign after Michael's verdict took about an hour and a half of it. One
  rebuild of the game file takes about two minutes. The next five heroes have not been measured.
- **Our advice:** keep this road for all six in the game. Spend on close-ups later, and only for the hero pictures.

## For whoever animates him (T-078)

- **Files:** `hero.fbx` with `colour`, `normal`, `mask` (red metal, green roughness, blue glow) and `hair` (with see-through edges). They are
  not in the repo. The scripts rebuild them in about two minutes.
- **Skeleton:** 43 bones, metres, z up in Blender, facing -y, arms half down as rest pose (not a T-pose). `root`, `pelvis`,
  `spine_01` to `spine_03`, `neck_01`, `Head`, then for `_l` and `_r`: `clavicle`, `upperarm`, `lowerarm`, `hand`, `thigh`, `calf`, `foot`, `ball`.
  The same names as `Tools/animation`, so `anim.py body` reads it. Set `mesh = "hero"`, `also = ["hair"]`, `costume = false`.
- **Bones without skin:** `middle_01_l`, `middle_01_r` at the knuckles, the point that hits. `chest` and `fx_origin` for effects. No fingers and no
  jaw: the fists are always closed and the face does not move.
- **Cloth bones:** `sash_a1-3` (front tail), `sash_b1-3` (back tail), `skirt_fl`, `fr`, `sl`, `sr`, `b`, each 1 and 2. They must move or the legs
  cut through. Rule that works: front panels take 85% of the thigh's turn, side panels 60% (`CLOTH` in `factory/show.py`).
- **Bend tests:** idle, last punch of Q, high kick, crossed guard, arms overhead, deep lunge, run. No tears at shoulder, elbow, hip or knee.
- **Watch out:** the gauntlets are huge. In a crossed guard they pass through each other and hide his face, so keep the wrists a hand's width apart
  and lower. With arms overhead the back fins come close to the head. From above the lead fist must stay outside the hair to be seen.

## What to install on Michael's PC

Nothing is installed now. Windows, RTX 4070 Ti, 12 GB. The scripts use a graphics card when Blender finds one and else the
processor (`factory/blender.py`). Not yet tried on a card: this cloud has none.

| What | Cost | What it does there |
|---|---|---|
| Python 3.13 with `bpy` 5.3.1, `numpy`, `pillow` | 0 | Runs the scripts and the gates. `bpy` is Blender as a Python package |
| `git` with Git Bash | 0 | Fetches the free body (`setup.sh`) |
| [Blender 5.3](https://www.blender.org/download/), optional | 0 | Only so that Michael can open and turn the hero himself |
| Unity 6 | already planned | Import, shader, true look in the game |
| Later, only if close-ups matter: ComfyUI 0.34 or newer with TRELLIS.2 | 0, about 8.5 GB of model files plus a background remover | Turns our own render into a richer head to rebuild |
| Not needed: Blender MCP | 0 | Our scripts run without it. [It lets any program that reaches its port run code](https://github.com/ahujasid/mcp-for-blender) |

**Licences around TRELLIS.2.** The model is MIT, its helpers are not all. The makers' own set-up uses RMBG-2.0 to cut out the background:
[not for commercial use without a paid agreement](https://huggingface.co/briaai/RMBG-2.0). Use [BiRefNet](https://huggingface.co/ZhengPeng7/BiRefNet)
(MIT), which the ComfyUI version loads, or give it our own render, which needs no cutting out. `nvdiffrast` and `nvdiffrec` have
[licences of their own](https://github.com/microsoft/TRELLIS.2). [ComfyUI's makers say theirs does without both](https://blog.comfy.org/p/trellis2-and-pixal3d-are-now-native). So: only the ComfyUI version.

TRELLIS.2 on 12 GB is not proven. The [makers ask for 24 GB](https://huggingface.co/microsoft/TRELLIS.2-4B/blob/main/README.md), a
[changed version](https://github.com/IgorAherne/TRELLIS.2-stableprojectorz) aims at 8 GB, and [users with 16 GB](https://github.com/microsoft/TRELLIS.2/issues/4)
report anything from fine to 90 minutes and holes in the mesh. Test one head before relying on it.

**The one question for Michael:** may we install Python with Blender on your PC and run our character scripts there? It is free.

## What refused us

`www.blender.org` answered 403, so Blender Studio's free body meshes were not used. Its file server answered, but that would have been
a way round. Polycount, one Tripo page and Side Effects failed to load. Riot's old article on Illaoi now only leads to the home page.
Riot's own lessons are videos, and their pages say little in text. Some Valve pages were empty to our reader and opened in a normal browser.

## Licences used

| Thing | Licence | In the repo |
|---|---|---|
| [MakeHuman](https://github.com/makehumancommunity/makehuman) base mesh, targets, weights, pinned at commit `a8bc2d54ff0ac92e78ff71431b1023eda42bf482` | [CC0 for assets](https://static.makehumancommunity.org/about/license.html). The program is AGPL: not run, not copied | The raw files not, `setup.sh` fetches them. What we made of them is: Jinwoo's body, since T-088. The makers' own words are in [IN-THE-REPO.md](../assets/IN-THE-REPO.md) |
| Blender | GPL, a tool. What it makes is ours | No |
| Clothes, hair, gauntlets, paint, surroundings, scripts | Ours | Scripts, and Jinwoo's finished mesh and pictures in `Game/Assets/Relay/Resources/Heroes/Jinwoo` |
