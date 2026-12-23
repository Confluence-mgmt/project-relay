# Braum's effects

Stone, dust, cold steel and the blue light in his stone. No fire: that is Jinwoo's. Everything is made from numbers, no picture files in the repo.

    python3 Tools/effects/braum/pictures.py --unity OUT         # the sprite sheets for Unity. Without --unity: for the film
    python3 Tools/effects/braum/wall.py OUT                     # the wall of Rampart, wall.obj, a colour on each point
    python3 -m unittest discover Tools/effects/braum/tests      # they may not promise more than the rules do
    python3 Tools/animation/braum/film.py OUT                   # all of it over his moves

| File | Is |
|---|---|
| `braum.toml` | **The timing table.** The words are Jinwoo's (`../jinwoo.toml`). New: `on` names the rule a row hangs on, so no tick of a rule is typed |
| `pictures.py` | The sheets. The shared ones of `../sheets.py` are dyed cold |
| `wall.py` | 20 hewn blocks, 8,700 triangles. `rise()` gives every point at any tick |
| `play.py` | Plays the table over drawn frames. The reference for what Unity must show |

What the picture tells the players:

- **Sweep:** the arc on the ground is the 110 degrees and 3.2 metres of the rules, with both ends drawn. A near miss looks like one.
- **Rampart:** from the press on a seam shows where the wall will stand, a bar marks each end, a dashed line shows what it hurts. On the tick of
  the rules the blocks are up, the middle first. When its time is over they sink within 5 ticks.
- **First block:** the octagon of his shield in light for 2.5 ticks, then a ring as wide as what he stops. **Later blocks** are small and gray, because half goes through.
- **Shoulder:** dust stays where he left and where each boot struck, scratches where he braked.

For Unity, on top of the points in `../README.md`:

1. `block_first`, `block_later`, `*_hit`, `wall_up`, `wall_shot` and `wall_down` start only on the server's event. `seam` may be predicted, the wall may not.
   Before that the blocks only stir under the seam. The middle one jumps one tick early, so on a cast that is stopped in that very tick it is seen for a moment. If the cast is stopped, the seam fades in 3 ticks and they sink.
2. The wall is a normal lit material with the colours of its points, and the mark glows. The blocks move in the vertex shader or as 20 small objects. What is
   more than 3 cm under the ground is laid flat there.
3. The ribbon of the axe hangs between two points of the bone `axe`: 0.60 metres up the haft, and 0.02 and 0.40 metres out to the edge.
4. `shine` is a point light if the PC can afford one.
5. Hit pause: 1.2 ticks for a blow, 1.6 for Sweep and the first block, 1.8 for the charge. Pose only, never the rules.

None of this has been opened in Unity.
