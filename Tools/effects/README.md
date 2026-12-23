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
| `dragon.py` | The dragon of R: a sculpted head and a body that follows the way its head has flown. Writes an OBJ |
| `stagecraft.py` | Plays the table over drawn frames. The reference for what Unity must show |

## What T-073 or its follower must hook up

**Done in T-088**, but for 10 (shake), 11 (bloom) and 12 (light). They are the first to drop, and nobody can judge them without the PC. The game does it in its own
way in four points. It has no particle systems, trails or blend trees: `Game/Assets/Relay/Runtime/Heroes` works out every pose and picture from the tick, so
somebody who comes into sight late sees the right moment. All sheets lie in one picture. The table is C#. Both come from here:

    python3 Tools/unity/bake.py effects        # after a change of jinwoo.toml or sheets.py. A test goes red when it was forgotten
    python3 Tools/unity/bake.py dragon         # after a change of dragon.py. DragonShape.cs has the way of its head, as film.py has it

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
   Rows with `_hit`, `q_heavy`, `w_parry`, `r_hit` start only on the server's event. Never show a hit the server has not confirmed.
4. **Join late.** The start is the server's cast tick, so a row whose tick has passed starts part way through or not at all.
5. **Trails.** `trail.png` as a ribbon from the knuckles (`middle_01_l`, `middle_01_r`) along the way the fist really came: Trail Renderer, on 2.6 ticks
   before a hit, its tail runs up to the fist and is gone 2.5 ticks after it. `[trail] foot` does the same for the heel of Dragon Kick.
   `flame.png` sits on a fist only while Q's last blow is loaded, and on both fists for the 210 ticks after a parry.
6. **Aura.** One skin of light, no flames on bones. A second pass on his own mesh: pushed out along the normals by `reach` x climbing noise, back faces
   only, weaker below the hips, plus a rim light on him. Its strength follows the curve of the move under `[aura]`.
7. **Phantom Step.** Three afterimages: `BakeMesh` of his pose at the ticks in `[ghosts]`, drawn with his own textures turned to grey and put through the
   fire ramp (`RAMP` in `sheets.py`), plus a bright edge. The first fades first, the edge lasts longest.
8. **The dragon.** One mesh, `python3 Tools/effects/dragon.py OUT` writes it stretched out along +x. The colours of its points are
   finished, light and all: draw it unlit. A vertex shader bends it: keep the way of its head as a list of points (one each tick), and put each slice of the body on the point of that way that lies as far
   back as the slice (`dragon.Way`, `dragon.build`). So it coils where the head coiled, and its tail still unwinds from Jinwoo while the head flies.
   - It wakes on the press and winds round him. That part is his own picture and may be predicted. It dives into the ground on 9 to 12.
   - From `free` on the head comes out of the broken ground and runs onto the shot's true place within 3 ticks. That part starts only on the server's shot. If the cast
     was cut short, the coil burns out in 3 ticks.
   - What is under the ground is not drawn. Draw it before the heroes and once more over them at `cover` (24%, 8% while it winds round him), so nobody inside is hidden.
   - It burns out in 3.5 ticks after the hit or at the end of its way.
9. **Hit pause.** `[look]`: on a confirmed hit his pose stays for 1 tick (light) or 2.5 ticks (heavy), then catches up within 3 ticks. Pose only.
   He keeps gliding, the next blow still lands on its tick. What he hits leans back by `flinch`.
10. **Camera shake** only for the last blow of Q, 7 cm, 0.1 s, only for the one who hits or is hit, **off by default** (SPEC 18).
11. **Bloom** in URP, low: threshold 0.86, intensity 0.8, small radius. The effects also read without it.
12. **Light.** Rows with `light` = colour and power of a short point light, 5 ticks. First thing to drop on a weak PC.
13. **Order in a big fight.** Drop first: sparks, dust, light, aura. Never drop: the fan of the cross, the guard crescent, the dragon.
14. **The step (T-090).** In the windup of a blow the match walks him after his foe, up to 1.1 m in 6 ticks. The clips `jinwoo_basic_r_step` and `_l_step` put the legs under that.
    - One 1D blend tree for each fist: `jinwoo_basic_r` at 0 metres, `_r_step` at 1.1. The number is how far he will have walked by the blow. The arms are the same in both, so
      only the legs blend. A test mixes them bone by bone, as Unity does.
    - Before tick 6 the number is a guess: the way to the foe now + the foe's speed away from him x the ticks left to 6, less the 2.0 m he reaches standing. Smooth it over about
      1.5 ticks. From tick 6 on it stays as it is until the clip ends.
    - The clips are in place. The match moves him, with his shadow, ring and health bar. A foot stays still on the ground if the way he goes in ticks 0 to 6 is the one from the simulation.
    - Rows with `bridge = true` start at the fist and are made as long as they must be to touch the foe (`Show.play` has the sum), at most to 2.35 m (`[step] far`).
    - `basic_hit` rides on the foe, not on the place of the hit. If the server says the blow missed, nothing of `basic_hit` plays.
15. **Stunned.** Three `star.png` that circle over the head, numbers under `[daze]`. The same for every hero. Start and end come from the server's status.
16. **The block.** `[[w]]` snaps up with his arms, then the `shield` row stays (`hold = true`) until the server says that the block is over, 75 ticks at most. It turns with him:
    to the cursor on the first tick, and then it stays. Each parry the server confirms plays `w_parry` and the clip `jinwoo_w_hit`. From the second one in the same block
    on, a row is made `again` times its size, so his arms stay in sight.
17. **His shadow stays on the ground.** In the air his soft shadow lies on his true place, the one the simulation has. It is the only thing that tells an enemy where he is.
18. **If the clip of R is drawn again with another `strike`** (`jinwoo_r.toml`), the rows of `[[r]]` from the strike on and `[dragon] free` move with it. If only the rules move, the game stretches both by itself.

Colour: his fire is red and gold on both teams. Who is friend or foe must come from the ground ring and the health bar, not from the fire.
`bolt` is somebody else's shot, only for the film.

## Borrowed

Looked for first, as rule one says. Kenney's free Particle Pack (CC0) was the best fit: kenney.nl answered 403 and OpenGameArt's
`robots.txt` shuts agents out, so both were left alone. The paid packs in `docs/assets/SHORTLIST.md` are Michael's decision. So these are our own.
Learned from Lost Ark's Striker and Breaker and from League: big sideways shapes, a white first frame, a few colours, gone fast. Nothing is copied.
