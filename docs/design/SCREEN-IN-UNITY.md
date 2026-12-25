# The screen in Unity

T-147, 23 December 2026. How the pictures of [SCREEN.md](SCREEN.md) get onto the screen of the game, and what that costs.

## The decision

**One mesh, one draw.** `PartPen` collects frames, icons, bars and letters in the order in which they are asked for and hands all of them to the graphics card at once. It does so inside `OnGUI`, so windows in the old
look (`HudPen`) lie below and above it as before, and each window can change its painter on its own day. Windows keep their logic.

| For one frame | IMGUI, as today | One mesh | Canvas (uGUI) |
|---|---|---|---|
| Draws, fight | about 270 | 1 | not counted |
| Draws, shop with the console | about 650 | 1 | not counted |
| New memory | 0 bytes of ours. What Unity makes itself is not known | 0 bytes of ours | not known |
| Processor time, as much as the shop | **not known** | 0.09 ms when the texts stay, 0.5 ms more if all 155 texts changed at once. In the cloud, not in Unity | not known |
| Round wait over a button, dark edge of letters, round portraits | not possible without a picture for each step | in the shader | needs shaders of its own too |
| Work | none | the pen, then one painter at a time | an extra package, and every window anew |

**What is counted:** the draws of IMGUI are the pictures and texts of T-129's drawings, a text twice because of its shadow. The mesh was counted in the cloud: 209 quads for the console, 2,403 for as much as the shop has (336 pictures, 155
texts), at 256 bytes a quad 0.6 MB a frame for the shop.
**What is timed, but not in Unity:** the milliseconds of the mesh, on GitHub's machine with .NET 10. Unity's Mono is slower. My guess is 2 to 4 times, so 0.2 to 0.4 ms for the shop. That is an estimate.
**What nobody knows yet:** the time of IMGUI on the PC, and everything on the graphics card. I found no number I would trust. That IMGUI puts nothing together into one draw is what [a forum answer of 2013](https://discussions.unity.com/t/drawtexturewithtexcoords-batching/503880) says, and it is old.

**The test that decides** is `PenMeasureTests.What_a_full_screen_costs` (play mode, on the PC, about 5 seconds). It draws the same 336 pictures and 155 texts both ways and writes lines that begin with `Relay pen:`: processor time, time from frame to
frame, new memory, draw calls. It is red when the pen is slower than IMGUI or makes something new on a frame. Then this page is wrong and only `PartPen` has to change, no window.

Why not Canvas: it would do the same work on the graphics card. But nothing of ours is in it, the package is not in the project, and all windows and their tests would be written anew.

## How it works

- `atlas.png` (2048 x 2048, all pieces at twice their size at 1080 lines, so sharp up to 4K) and `atlas.bytes` (a line for each piece). `Tools/unity/atlas.py <folder>` packs them from single pictures and `parts.csv`.
- A piece that stretches keeps its corners. Shadow and glow hang out of a piece (`pad`), its place is always the thing itself.
- The shader (`RelayPen.shader`) does all that changes: cut corners and round masks, grey, dark, the wait that goes round, rings, bars, glow, letters with a dark edge and a soft shadow. So there is one picture for each icon and not
  five.
- Letters come from Unity's own picture of letters. A text that says the same at the same place in the list keeps its corners from the last frame. When Unity lays its letters out anew, all are found again before the draw.
- Letters are never smaller than 10 pixels. All else goes with the window, 1280 x 720 to 3440 x 1440.
- Memory: the atlas is about 5.6 MB on the graphics card (one byte a point and a third for the smaller copies), counted.

## For whoever draws the pieces (T-129)

A folder of PNGs with their transparency, without letters in them, twice as large as at 1080 lines, and `parts.csv`: `name,pad,left,top,right,bottom`. `pad` is how far the shadow hangs out on each side. The other four are what never stretches,
counted from the thing itself, all 0 for a piece that only scales as a whole.

- **Names:** kind, thing, size or state: `slot-70-brass`, `icon-iron_soles` (as in the table of items), `ability-jinwoo-q`, `spec-iron_body`, `portrait-kite`, `ring-32-ember`, `sign-armor`.
- Nothing in the middle of an edge that stretches (rivet, star). A frame with such a thing is one whole piece, as `console` is.
- Icons 144 x 144 and portraits 232 x 232, to the edge, not greyed, without frame and mask.
- **Colour-blind sets:** whatever is blue or red because of a team comes in light grey. The pen multiplies it with the colour of the team.
- **Room:** 76 pieces fill 62%. The shop and the small map have to come as frames that stretch, or a second size of the atlas is needed.

The pieces that are in now were cut from T-129's own programs at 8ddee4dd. They are placeholders until T-129 hands over the final ones under the same names.

## The console beside its drawing

Above T-129's picture, below what `ConsolePainter` draws, with the same numbers. The lower one was not made by Unity: a program does with every corner what the shader does. Letters, places and colours can differ a little on the PC.

![](pictures/console-in-the-pen.png)

## Not proven

- Nothing of this has run in Unity: neither the shader nor the draw inside `OnGUI`.
- **Colours:** the project works in linear light. The shader turns its colours at the end, as Unity's picture is expected to want it. If everything is too bright or too dark on the PC, it is this one line. Half see-through things, such as shadows, are
  mixed in linear light and can look a little lighter than in the drawing.
