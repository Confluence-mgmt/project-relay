# Jinwoo's effects

A few small sources, no picture files in the repo. Everything can be made again in half a minute:

    pip install numpy scipy pillow opencv-python-headless     # opencv only for the film
    python3 Tools/effects/sheets.py --unity OUT               # the sprite sheets for Unity: PNG and sheets.json (columns, rows, frames)
    python3 Tools/effects/sheets.py OUT                       # the same for the film. Not for Unity, see point 1
    python3 -m unittest discover Tools/effects/tests          # effects must not promise more than the simulation does

| File | Is |
|---|---|
| `jinwoo.toml` | **The timing table.** What plays on which tick, where, how big, how long, how it fades, where the camera shakes |
| `sheets.py` | The sprite sheets, drawn from numbers |
| `stagecraft.py` | Plays the table over drawn frames. The reference for what Unity must show |

## What T-073 or its follower must hook up

**Done in T-088**, but for 10 (shake), 11 (bloom) and 12 (light). They are the first to drop, and nobody can judge them without the PC. The game does it in its own
way in four points. It has no particle systems, trails or blend trees: `Game/Assets/Relay/Runtime/Heroes` works out every pose and picture from the tick, so
somebody who comes into sight late sees the right moment. All sheets lie in one picture. The table is C#. Both come from here:

    python3 Tools/unity/bake.py effects        # after a change of jinwoo.toml or sheets.py. A test goes red when it was forgotten

1. **One material.** Unlit, transparent, blend `One, OneMinusSrcAlpha`, no depth write. The sheets are premultiplied, so this one mode gives both
   the hot core and the dark edge. Import as sRGB, alpha is not transparency-from-grey, mipmaps on, no premultiply again. Steel and red effects share it.
   - **Use the sheets made with `--unity`.** Our project is in Linear colour space, and there [Unity decodes the colour on reading and blends
     light](https://docs.unity3d.com/Manual/linear-color-space.html). The film blends screen values. With the film's sheets a soft red edge comes out 15% too dark.
     `--unity` changes colour and alpha for that (`for_unity`): exact on the stone of our arena, up to 7% off in one colour on much darker or lighter ground. The shader needs no colour step.
   - **A fade multiplies colour and alpha**, in the shader: `return tex2D(_MainTex, i.uv) * i.color.a;`. With alpha alone an effect gets brighter as it fades and
     never goes. So the strength goes in the alpha of the particle, trail or material, and its colour stays white: Unity may convert colours for Linear, and that
     would bend the fade. Do not use a ready-made shader that multiplies the colour by the picture's alpha once more.
   - Colours in our code (`RAMP`) are screen values. A `Color` property is converted by Unity, a number typed into a shader is not.
   - `Tools/effects/tests` takes one soft pixel down both paths and proves these numbers.
2. **Read the table.** One row is one particle system with one particle: sheet animation over the life, size, and strength (`fade`) by the rule in point 1. `plane` tells the kind:
   ground and flat = horizontal billboard turned to the aim. aim = stretched along the aim. cam = turned to the aim as seen on screen. up = vertical billboard.
3. **Two starts.** Rows named after a move (`basic_r`, `basic_l`, `q`, `w`, `e`, `r`) start with the cast's own start tick and may be predicted.
   Rows with `_hit`, `q_heavy`, `w_block`, `r_hit` start only on the server's event. Never show a hit the server has not confirmed.
4. **Join late.** The start is the server's cast tick, so a row whose tick has passed starts part way through or not at all.
5. **Trails.** `trail.png` as a ribbon from the knuckles (`middle_01_l`, `middle_01_r`) along the way the fist really came: Trail Renderer, on 2.6 ticks
   before a hit, its tail runs up to the fist and is gone 2.5 ticks after it. `[trail] foot` does the same for the heel of Dragon Kick.
   `flame.png` sits on a fist only while Q's last blow is loaded, and on both fists for the 210 ticks after a perfect block.
6. **Aura.** One skin of light, no flames on bones. A second pass on his own mesh: pushed out along the normals by `reach` x climbing noise, back faces
   only, weaker below the hips, plus a rim light on him. Its strength follows the curve of the move under `[aura]`.
7. **Phantom Step.** Three afterimages: `BakeMesh` of his pose at the ticks in `[ghosts]`, drawn with his own textures turned to grey and put through the
   fire ramp (`RAMP` in `sheets.py`), plus a bright edge. The first fades first, the edge lasts longest.
8. **The dragon.** No mesh. `drake.png` is the head: a flat quad lying along the aim, with its middle just behind the shot's own place. Behind it a ribbon
   (`trail.png`) and flame billboards along a wave: the numbers are under `[dragon]`, the formula is `spine` in `Show.shot`. Draw it **before** the heroes
   and once more over them at `cover` (22%), so nobody inside it is hidden. Never predict it. It burns out in 3 ticks.
9. **Hit pause.** `[look]`: on a confirmed hit his pose stays for 1 tick (light) or 2.5 ticks (heavy), then catches up within 3 ticks. Pose only.
   He keeps gliding, the next blow still lands on its tick. What he hits leans back by `flinch`.
10. **Camera shake** only for the last blow of Q, 7 cm, 0.1 s, only for the one who hits or is hit, **off by default** (SPEC 18).
11. **Bloom** in URP, low: threshold 0.86, intensity 0.8, small radius. The effects also read without it.
12. **Light.** Rows with `light` = colour and power of a short point light, 5 ticks. First thing to drop on a weak PC.
13. **Order in a big fight.** Drop first: sparks, dust, light, aura. Never drop: the fan of the cross, the guard crescent, the dragon.
14. **The lunge (T-090).** A blow on a hero may land on someone up to 2.35 m away, and in the rules Jinwoo walks after him during the windup. One number drives it all:
    `reach` = metres to the foe when the blow lands, kept between 2 and 2.35.
    - One 1D blend tree for each fist: `jinwoo_basic_r` at 2.0, `_r_mid` at 2.18, `_r_far` at 2.35, the same for `_l`. All have the same length and the same
      ticks, so only the pose blends. A test mixes them bone by bone, as Unity does.
    - Before tick 6: distance now + the foe's speed away from him x the ticks left to 6. Smooth it over about 1.5 ticks. Up to tick 3 the three clips are
      nearly the same, so a wrong guess does not show. From tick 6 on it stays as it is until the clip ends.
    - His place comes from the match and moves up to 1.1 m in the windup, with his shadow, ring and health bar. Then the legs have to walk under the punch, as in Q.
      The clips were made for one who stands (T-082): for a step they still need the running legs.
    - Rows with `bridge = true` start at the fist and are made as long as they must be to touch the foe (`Show.play` has the sum). Rows with `beyond` play
      only when the foe is further away than that.
    - `basic_hit` rides on the foe, not on the place of the hit. In our film it stays behind when he dashes on, and that looks like a miss.
    - If the server says the blow missed, nothing of `basic_hit` plays.
15. **Stunned.** Three `star.png` that circle over the head, numbers under `[daze]`. The same for every hero. Start and end come from the server's status.

Colour: his fire is red and gold on both teams. Who is friend or foe must come from the ground ring and the health bar, not from the fire.
`bolt` is somebody else's shot, only for the film.

## Borrowed

Looked for first, as rule one says. Kenney's free Particle Pack (CC0) was the best fit: kenney.nl answered 403 and OpenGameArt's
`robots.txt` shuts agents out, so both were left alone. The paid packs in `docs/assets/SHORTLIST.md` are Michael's decision. So these are our own.
Learned from Lost Ark's Striker and Breaker and from League: big sideways shapes, a white first frame, a few colours, gone fast. Nothing is copied.
