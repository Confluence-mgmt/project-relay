# The animation workshop

A move is a text file in `clips/`. It holds a few poses, the tick each pose is on, and how the body arrives there. One
command turns it into pictures, a film or FBX files. How to make a move look good: `docs/animation/HOW.md`.

Needs Python 3.11 or newer with `numpy`, and `Pillow` for pictures (`pip install numpy pillow`). Pictures also need ffmpeg.

    Tools/animation/setup.sh                              # once: Blender 5.3.1 and the free body, about 1.5 GB, outside the repo
    python3 Tools/animation/anim.py check                 # feet, jumps, loops, limbs, hit ticks, old FBX files. No Blender
    python3 Tools/animation/anim.py sheet jinwoo_q out/   # contact sheet and short video: game camera and close up
    python3 Tools/animation/anim.py look jinwoo_r x.jpg 0 6 24   # a few ticks, quickly
    python3 Tools/animation/anim.py film one out/             # whole fight with effects, game camera, Cycles. Slow: about 3 seconds a frame
    python3 Tools/animation/anim.py reel out/             # short film: standing, running, sideways, backing away
    python3 Tools/animation/anim.py fbx                   # writes fbx/, then reads every frame of every file back
    python3 Tools/animation/anim.py body                  # reads the skeleton of a new body
    python3 -m unittest discover Tools/animation/tests    # the tests. No Blender

`jinwoo_q@90` is Q while he runs to his left, `jinwoo_w_walk@90` his block. 0 is ahead, -90 his right, 180 backwards. `RELAY_ANIM_HOME` moves the big folder.
The .NET check never touches this folder's tools.

## Change a move

1. Open the clip, change a pose or a tick. x is his right, y forward, z up, in metres. Rotations are
   [turn left, lean forward, lean right] in degrees. `side = "l"` mirrors a pose.
2. `hand_r` is a place in front of him, `guard_r` a place that rides with the chest. A key without `pose` moves only what it names.
3. `arrive = "fast"` makes a hit snap. Leave it out for a pose the eye should rest on.
4. Run `check`, then `sheet`, and look at the sheet. Write what is wrong before changing anything.

5. Run `fbx` last. `check` fails while an FBX is older than its clip.

## Change the body

Everything about the body is in `body.toml`: its skeleton file, the model (glTF, GLB or FBX), the mesh name, the effect
sockets, and bone names if they differ from ours.

1. Put the new values in `body.toml`, with a new `rig` name and `costume = false`. The stand-in clothes fit only the free body.
2. Run `body`. It writes the skeleton file and refuses a body that does not fit, with the reason. Arms may rest in a T or an A.
3. Run `check`, change what it names, then `sheet` and `fbx`.

The body in use is Jinwoo's own: put `hero.fbx` and its four pictures (`Tools/characters`) in `$RELAY_ANIM_HOME/assets/jinwoo`.
A move that shares his stance says `use = "jinwoo_stance"`. `[[air]]` lifts and turns the whole body.
`upper = "clip"` takes chest, arms and head from another clip and leaves only the legs to this one. `walk` = metres the match moves him: the feet are then places on the ground.
`rise`, `strike` and `free` are marks for `clip.fit`, which plays a clip on other ticks. `[limits]` lets one clip be faster than the checks allow, and says so.

To try a body without touching the file, point `RELAY_ANIM_BODY` at a copy. FBX models are read but not yet tried.

## What the checks call right

- A fist must come within 3 cm of its full reach no more than a quarter tick before or after its hit.
- A foot is on the ground when its ball is under 2 cm, whatever the clip file says. From then on it may move 1.3 cm.
- The last pose of a move that does not loop is its guard, within 1 cm and 2 degrees.

## Parts

| File | Does |
|---|---|
| `relay_anim/rig.py` | Hips, chest, head, hands and feet to every bone |
| `relay_anim/tracks.py` | Keys to curves |
| `relay_anim/gait.py` | Running legs in any direction, feet pinned to the ground |
| `relay_anim/clip.py` | Reads clips, joins upper body and legs |
| `relay_anim/checks.py` | The checks. Speed limits sit just above the fastest move we want, so change them with care |
| `relay_anim/show.py`, `reel.py` | Sheets, trails and film |
| `relay_anim/cloth.py` | Skirt and sash on the body's own cloth bones, baked into the clip |
| `relay_anim/film.py` | Fights for the film: moves joined, hit pause, effects from `Tools/effects` |
| `relay_anim/body.py` | Reads `body.toml` |
| `relay_anim/deliver.py` | FBX files, and `fbx/made-from.json`, which says which clip each was made from |
| `blender/` | Drawing, FBX and reading a body. The only part that needs Blender |

## FBX files

One skeleton, no mesh, 60 frames a second, in place. Jinwoo's 43 bones, cloth and the sockets `chest` and `fx_origin` included.
`hand_L`, `hand_R`, `foot_L`, `foot_R` are named as the spec asks. Not yet opened in Unity.

## What we used and its licence

| Thing | Source | Licence | In the repo |
|---|---|---|---|
| Superhero_Male_FullBody | Quaternius, [Universal Base Characters](https://quaternius.com/packs/universalbasecharacters.html), Standard, free. Fetched from a pinned public copy because itch.io only answers a browser | CC0 1.0, text comes with the download | Only its bone positions, in `rigs/` and `fbx/` |
| Universal Animation Library | Quaternius, [page](https://quaternius.com/packs/universalanimationlibrary.html) | CC0 1.0 | No. Only measured, for `HOW.md` |
| Blender 5.3.1 as `bpy` | [PyPI](https://pypi.org/project/bpy/) | GPL. It is a tool, what it makes is ours | No |
| Poses, clips, costume, effects | Made here | Ours | Yes |
