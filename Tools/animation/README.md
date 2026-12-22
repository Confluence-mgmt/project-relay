# The animation workshop

A move is a text file in `clips/`. It holds a few poses, the tick each pose is on, and how the body arrives there. One
command turns it into pictures, a film or FBX files. How to make a move look good: `docs/animation/HOW.md`.

    Tools/animation/setup.sh                              # once: Blender 5.3.1 and the free body, about 1.5 GB, outside the repo
    python3 Tools/animation/anim.py check                 # feet, jumps, loops, limbs, hit ticks. Numpy only
    python3 Tools/animation/anim.py sheet jinwoo_q out/   # contact sheet and short video: game camera and close up
    python3 Tools/animation/anim.py reel out/             # short film: standing, running, sideways, backing away
    python3 Tools/animation/anim.py fbx                   # writes fbx/
    python3 -m unittest discover Tools/animation/tests    # the tests. No Blender

`jinwoo_q@90` is Q while he runs to his left. 0 is ahead, -90 his right, 180 backwards. `RELAY_ANIM_HOME` moves the big folder.
The .NET check never touches this folder's tools.

## Change a move

1. Open the clip, change a pose or a tick. x is his right, y forward, z up, in metres. Rotations are
   [turn left, lean forward, lean right] in degrees. `side = "l"` mirrors a pose.
2. `hand_r` is a place in front of him, `guard_r` a place that rides with the chest. A key without `pose` moves only what it names.
3. `arrive = "fast"` makes a hit snap. Leave it out for a pose the eye should rest on.
4. Run `check`, then `sheet`, and look at the sheet. Write what is wrong before changing anything.

A new hero needs new clip files, and a new `rigs/*.json` from `blender/dump_rig.py` if the body differs.

## Parts

| File | Does |
|---|---|
| `relay_anim/rig.py` | Hips, chest, head, hands and feet to every bone |
| `relay_anim/tracks.py` | Keys to curves |
| `relay_anim/gait.py` | Running legs in any direction, feet pinned to the ground |
| `relay_anim/clip.py` | Reads clips, joins upper body and legs |
| `relay_anim/checks.py` | The checks. Speed limits sit just above the fastest move we want, so change them with care |
| `relay_anim/show.py`, `reel.py` | Sheets, trails and film |
| `blender/` | Drawing, FBX and reading a body. The only part that needs Blender |

## FBX files

One skeleton, no mesh, 60 frames a second, in place. 65 bones of the free body plus the sockets `chest` and `fx_origin`.
`hand_L`, `hand_R`, `foot_L`, `foot_R` are named as the spec asks. Not yet opened in Unity.

## What we used and its licence

| Thing | Source | Licence | In the repo |
|---|---|---|---|
| Superhero_Male_FullBody | Quaternius, [Universal Base Characters](https://quaternius.com/packs/universalbasecharacters.html), Standard, free. Fetched from a pinned public copy because itch.io only answers a browser | CC0 1.0, text comes with the download | Only its bone positions, in `rigs/` and `fbx/` |
| Universal Animation Library | Quaternius, [page](https://quaternius.com/packs/universalanimationlibrary.html) | CC0 1.0 | No. Only measured, for `HOW.md` |
| Blender 5.3.1 as `bpy` | [PyPI](https://pypi.org/project/bpy/) | GPL. It is a tool, what it makes is ours | No |
| Poses, clips, costume, effects | Made here | Ours | Yes |
