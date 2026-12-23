# How we make animation

Checked 22 December 2026. Written for people who build heroes here. The tool is `Tools/animation`, the first proof is
[JINWOO-Q.md](JINWOO-Q.md). All his moves with effects: [JINWOO-MOVES.md](JINWOO-MOVES.md).

## What the best say

| Source | What we take |
|---|---|
| [Riot, character animation](https://www.riotgames.com/en/artedu/character-animation) | An animation is only as good as its poses. Then timing and spacing. Then how clips blend, because players interrupt everything |
| [Skullgirls, Mariel Cartwright, GDC 2014, slides](https://media.gdcvault.com/GDC2014/Presentations/Cartwright_Muriel_Animation_Bootcamp_Fluid.pdf) | A hit is four parts: anticipation, smear, key pose, return. One frame of anticipation is enough for a player's hero. Hold key poses longer and use fewer in-betweens. Overshoot by a frame. She made one move better by cutting 45 frames to 29 |
| [Overgrowth, David Rosen, GDC 2014](https://gdcvault.com/play/1020583/Animation-Bootcamp-An-Indie-Approach) | A small team can get fluid motion from very few key poses, with code doing the curves between them |
| [Gears of War, inertialization, GDC 2018, slides](https://cdn.gearsofwar.com/thecoalition/publications/GDC%202018%20-%20Inertialization%20-%20High%20Performance%20Animation%20Transitions%20in%20Gears%20of%20War.pdf) | Do not cross-fade two moves. Start the new one at once and let the old pose's leftover speed die out over a few frames |
| [Unreal, pose warping](https://dev.epicgames.com/documentation/en-us/unreal-engine/pose-warping-in-unreal-engine) | One run can cover many directions: turn the hips part of the way, let the legs do the rest, keep the chest on target |
| [Overwatch, Matt Boehm, GDC 2017](https://www.gdcvault.com/play/1024319/Animation-Bootcamp-The-First-Person) | Listed for whoever does the next hero. We read the summary only |
| [Unity, avatar masks](https://docs.unity3d.com/6000.0/Documentation/Manual/class-AvatarMask.html) | The engine's own way to run legs and arms from different clips |

Not reachable from here: Riot's Xayah animation breakdown (Vimeo asks for a person). We have not watched the videos,
only read the pages and slides.

## Our rules

1. **Poses first.** Six or seven poses per move. If the pose does not read as a small dark shape from above, no curve saves it.
2. **From above, size is sideways.** Height is squashed by the camera. Twist the chest, spread the elbows, step wide, lean.
3. **Fast and slow must differ.** Two ticks for a quick blow to land, then a held pose. Seven ticks to load the heavy one,
   four held low, three to land.
4. **Save the biggest shape for the biggest hit.** The four quick blows are kept small on purpose, so the cross looks huge.
5. **Hips lead, then chest, then fist.** One tick and a fifth of a tick in Q. That order is what reads as weight.
6. **The curve arrives at full speed and stops dead.** Never ease into a hit.
7. **Move the legs apart from the arms.** Feet get places on the ground and stay there. The chest stays on the locked
   direction. The hips sit between: they turn half way to the run and give way when the chest twists far.
8. **Back away instead of turning round.** Past 100 degrees from the aim he back-pedals.
9. **Trails belong to the effect, not the clip.** They start at the knuckles, lie on the way the fist really came, thin out behind and are gone
   two or three ticks after the hit. A shape that only floats near the arm reads as a sausage.
10. **Freeze on impact, only in the picture.** On a hit, hold the attacker's pose and the victim's flinch for a moment: about one
   tick (two frames at 60) for a quick blow, two to three ticks for the cross. Those numbers are our starting guess, to be
   tuned by eye. The freeze is drawn by the client on a confirmed hit. The match clock, movement, hit ticks and cooldowns never
   wait for it. Afterwards the drawing catches up quickly, so the next blow still lands on its tick. He keeps gliding while his
   upper body holds, because he may run during Q. Skullgirls' designer calls a game without this freeze a mistake (slides above).
11. **Both fists must show.** At real size a fist in front of the head or hip is gone. Between blows keep one fist out in front
   and the other at the hip with the elbow drawn back, as in kung fu. A hanging back hand looks tired from the side. Judge it at 56 pixels a metre, which is what `sheet` draws.
12. **Look before you believe.** The checks catch slides, jumps and late hits. They cannot see a dull pose.

## Why we make the moves and do not take them from a library

We measured the free Quaternius clips against what Q needs:

| | Their punch | Our quick blow | Our cross |
|---|---:|---:|---:|
| Fist speed, metres a second | 10 | 22 to 30 | 28 to 33 |
| Length | 25 to 30 frames | 9 ticks to the next blow | 16 ticks from the blow before |

Library punches are true to life. That looks slow and small from our camera, and five of them do not fit in 57 ticks.
Library clips stay useful for idle, hurt, death and as a pose reference. Free motion capture probably has the same
problem, since it also records real people. We did not need it for Q or the run and did not test it.

## Tools we looked at

| Tool | Verdict |
|---|---|
| [Blender 5.3.1 as a Python module](https://pypi.org/project/bpy/) | Used, for drawing and FBX only. Works without a window or graphics card |
| [remi-kailli animation skill](https://github.com/remi-kailli/blender-procedural-animation-skill), MIT | Its running numbers (step time, ground time, hip movement) and the idea of pinning the ball of the foot guided our gait. No code taken |
| [EL4CTEO blender skills](https://github.com/EL4CTEO/blender-skills), MIT | Its loop check, which also compares speed over the seam, shaped ours. No code taken |
| blender-cli, Blender MCP servers | Not used. They steer an open Blender. A script file is simpler and repeatable |
| Rigify | Not used. The solver places hands and feet directly, so no control rig is needed |

## Moving a clip to another body

Hero bodies will come from free sources, so a clip must not belong to one body.

- **In Unity, the normal way.** The clips sit on a plain human skeleton: hips, three spine bones, neck, head, collarbones, arms, legs,
  toes and fingers, resting in a T. Import the new body as Humanoid, let Unity match its bones, and play the same clip.
  Unity carries over joint angles, so a clip works on a body of another size. Hands and feet land a little differently
  when arms or legs are longer. Turn on foot IK and look at the feet.
- **For a hero who stays: solve it again.** Name the new body in `Tools/animation/body.toml`, run `anim.py body`, then
  `check`, `sheet` and `fbx`. Poses are places and angles, not bone keys, so fists still land on their ticks and feet still do not slide.
  Different bone names go in the same file under `[bones]`. If the body is much
  taller or shorter, the hand places in the clip need a pass too.
- **Pick bodies that have** one skeleton of the human kind, a T or A rest pose, and no licence that forbids changes. Hands must lie in line with the
  arms. A body that does not fit is refused with the reason.

We tried the second way on the free female body of the same family. The run needed nothing. For Q the checks asked for four
small touch-ups: shorter reaches on blow 4 and on the cross, blow 4 landing 0.05 tick later, and one knee less bent. An A
pose rest was tested on a changed copy of our own body. The Unity way has not been tried yet.

## How it fits in Unity

- Bring in the FBX files as Humanoid, 60 frames a second. Hit tick 5 is frame 10.
- **Run and Q together:** use the eight `jinwoo_q_*` clips in one 2D blend by direction from the aim, driven by the server's
  cast tick. Hips and legs were made to fit each other in them. A masked upper body over the run is the simpler second
  choice, but it loses the hips, and with them part of the weight.
- Start and stop Q with a blend of about three ticks. Inertial blending is better if the engine setup allows it.
- Skirt and sash are in the clips of a body that has cloth bones. Hair is stiff. Trails and sparks follow `hand_L` and `hand_R`.
- We have not opened these files in Unity. Blender reads them back within half a millimetre of the solved clip.
