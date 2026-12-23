# Jinwoo's effects

Three small sources, no picture files in the repo. Everything can be made again in half a minute:

    pip install numpy scipy pillow opencv-python-headless     # opencv only for the film
    python3 Tools/effects/sheets.py OUT                       # the sprite sheets as PNG and sheets.json (columns, rows, frames)
    python3 Tools/effects/dragon.py OUT                       # the dragon of R: head and body as OBJ, and how the body moves
    python3 -m unittest discover Tools/effects/tests          # effects must not promise more than the simulation does

| File | Is |
|---|---|
| `jinwoo.toml` | **The timing table.** What plays on which tick, where, how big, how long, how it fades, where the camera shakes |
| `sheets.py` | The sprite sheets, drawn from numbers |
| `dragon.py` | The dragon's mesh and the wave that runs through it |
| `stagecraft.py` | Plays the table over drawn frames. The reference for what Unity must show |

## What T-073 or its follower must hook up

1. **One material.** Unlit, transparent, blend `One, OneMinusSrcAlpha`, no depth write. The sheets are premultiplied, so this one mode gives both
   the hot core and the dark edge. Import as sRGB, alpha is not transparency-from-grey, mipmaps on, no premultiply again. Steel and red effects share it.
2. **Read the table.** One row is one particle system with one particle: sheet animation over the life, size, colour alpha. `plane` tells the kind:
   ground and flat = horizontal billboard turned to the aim. aim = stretched along the aim. cam = turned to the aim as seen on screen. up = vertical billboard.
3. **Two starts.** Rows named after a move (`basic_r`, `basic_l`, `q`, `w`, `e`, `r`) start with the cast's own start tick and may be predicted.
   Rows with `_hit`, `q_heavy`, `w_block`, `r_hit` start only on the server's event. Never show a hit the server has not confirmed.
4. **Join late.** The start is the server's cast tick, so a row whose tick has passed starts part way through or not at all.
5. **Trails.** `trail.png` as a ribbon from the knuckles (`middle_01_l`, `middle_01_r`) along the way the fist really came: Trail Renderer, on 2.6 ticks
   before a hit, its tail runs up to the fist and is gone 2.5 ticks after it. `[trail] foot` does the same for the heel of Dragon Kick.
   `flame.png` sits on a fist only while Q's last blow is loaded, and on both fists for the 210 ticks after a perfect block.
6. **Aura.** One skin of light, no flames on bones. A second pass on his own mesh: pushed out along the normals by `reach` x climbing noise, back faces
   only, weaker below the hips, plus a rim light on him. Its strength follows the curve of the move under `[aura]`.
7. **Phantom Step.** `BakeMesh` of his pose at the three ticks in `[ghosts]`, one crimson material with a bright rim, gone in 7 ticks.
8. **The dragon.** Mostly flame billboards along `spine()` in `dragon.py`, with a slim mesh inside: `dragon_head.obj`, and `dragon_body.obj` bent in the vertex
   shader. Vertex red is the heat, the ramp is `RAMP` in `sheets.py`. Draw it **before** the heroes and once more over them at `cover` (22%), so nobody inside
   it is hidden. Its place is the shot's own place, never a prediction. It burns out in 3 ticks.
9. **Hit pause.** `[look]`: on a confirmed hit his pose stays for 1 tick (light) or 2.5 ticks (heavy), then catches up within 3 ticks. Pose only.
   He keeps gliding, the next blow still lands on its tick. What he hits leans back by `flinch`.
10. **Camera shake** only for the last blow of Q, 7 cm, 0.1 s, only for the one who hits or is hit, **off by default** (SPEC 18).
11. **Bloom** in URP, low: threshold 0.86, intensity 0.8, small radius. The effects also read without it.
12. **Light.** Rows with `light` = colour and power of a short point light, 5 ticks. First thing to drop on a weak PC.
13. **Order in a big fight.** Drop first: sparks, dust, light, aura. Never drop: the fan of the cross, the guard crescent, the dragon.

Colour: his fire is red and gold on both teams. Who is friend or foe must come from the ground ring and the health bar, not from the fire.
`bolt` is somebody else's shot, only for the film.

## Borrowed

Looked for first, as rule one says. Kenney's free Particle Pack (CC0) was the best fit: kenney.nl answered 403 and OpenGameArt's
`robots.txt` shuts agents out, so both were left alone. The paid packs in `docs/assets/SHORTLIST.md` are Michael's decision. So these are our own.
Learned from Lost Ark's Striker and Breaker and from League: big sideways shapes, a white first frame, a few colours, gone fast. Nothing is copied.
