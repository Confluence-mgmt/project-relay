# Vex

T-141. Scripts: `Tools/characters/vex`. Pictures and the finished files stay outside the repo.

## Who he is

The adder. Everything he does in the rules is a snake: he sheds what holds him (W), strikes and is gone (E), and leaves
the line he struck along behind him (R). So his body says it once, and loudly.

| Sign | Shows |
|---|---|
| A cobra's hood: close round the skull, spread broad and flat beside the jaw, three ribs on each side with darker skin between them, and in again under the scarf. No hem, no beak. A dark split diamond on the crown and one behind | Who he is, from above, in one shape. The diamond is his mark in the rules, the same one that stands over a marked enemy |
| A thick scarf in acid green, split into two long tails | The split scarf of SPEC 36, a forked tongue. It is the one long shape behind him, and it shows where he came from |
| Two curved blades like fangs, held wide and low, points turned in | A pair of jaws, open towards the enemy. Broad and bright, or they are lost at 75 pixels |
| Bone plates down his belly, a dark suit with small scales | A snake's belly. Light above, dark legs |

- **Low profile:** he crouches deeper than anyone, his chest leans over his front knee. Lean arms, narrow shoulders, long legs.
- **Colours:** acid green, bone, midnight teal, cold steel. No gold: the other three wear it.
- **His face** is long and hard, with pale green eyes and slit pupils. A dark band runs through both eyes to the temples, as on an adder.

**Why nobody takes him for another:**

| Hero | Is | Vex is |
|---|---|---|
| Jinwoo | Black spiky hair, bare arms, red cloth, two huge fists, wide shoulders | A pale smooth hood, covered arms, green tails, long thin blades, narrow. No hair, no red, no skin but the face |
| Braum | A blue square with a shield | A low wedge |
| Kite | Upright, copper hair, one tall bow | Bent, two small curves, green |
| Sable | A violet triangle, wide at the ground | Widest at the head and hands, thin at the ground |
| Mira | Rings, bronze and jade, a tall staff, upright | No ring, no staff, yellow-green and bone |

**His two trees, planned on the body** (T-062): the left blade carries chevrons that point back to him (Hit and Run), the right one has teeth along its back (Executioner).

## Looked at before making it

| Thing | Verdict |
|---|---|
| MakeHuman's free body, CC0 | Used, as for the others |
| [Poly Haven](https://polyhaven.com/models), CC0: ornate medieval dagger, machete, fish knife, antique katana, wooden handle saber | Straight, true to life and thin. At our camera a true blade is two pixels wide. Not used |
| Hooded figures in `docs/assets/FREE-HEROES.md` | A plain hood, or an uploader's mark instead of a maker's licence. Not used |
| Braum's tools (`smithy.py`, `finish.py`, T-101) and Kite's hands (T-108) | Ours. Copied here, because those branches are not on main yet |

## The blind judge and what came of it

First body, 25 December 2026 (`/home/claude/keep/vex/body1`, never in the repo): game size 7, silhouette 7.5, colours 6.5, one game with the others 6.5, close up 5.
The design stands: scarf and blades stay. The second body (`body2`) answers him and **has not been judged yet**.

| What he said | Now |
|---|---|
| The hood is a bucket hat, close up too near another game's assassin | Done: a cobra's hood, see above. No beak, on purpose |
| Scales uneven, cracks at the breastbone, streaks on the back | Done: the trunk is unrolled once for all scales (`around` in `vex.py`), 20 large ones round the shoulders, 42 small ones round the waist |
| Legs and boots sink into the ground | Done: trousers and boots lighter, bone shins, one green strap on the front thigh, bracers and boots about 15% heavier |
| Hands open, handles thin, belt floats | Done: fingers closed further, handles 30% thicker, the belt bends with the trunk. Two pouches, two vials |
| Brows, sneer or scar, eye paint, scarf | Done: lower brows, one corner of the mouth up, a clearer scar, a scarf of three flat turns. The paint is the same on both sides, the hood hides one end from a quarter |
| The green must not sink into grass | Done: a yellower green, and `ON=0,-4.9 show.py ... game` puts him on grass |

**Open:** thin pale streaks on the dark front of the hood's wings, probably from the bake. The two sheets above still have to go to a judge.

## The moves, where they stand

First drafts of all of them are in `Tools/animation/vex/clips`. Nobody has looked at them in pictures yet. `python3 Tools/animation/vex/moves.py check` says:

- **Pass:** idle, run, the first basic cut, W with block and without, Q while he runs backwards.
- **Fail:** the second basic cut and R (an upper arm jumps), Q (his head is thrown a little too fast, a knee bends too far while he runs), E and its way back
  (a foot slides 1 to 2 cm), stun (a foot slides), death and victory (a leg is asked to be longer than it is).
- Every tick and reach is read by name from `VexKit.cs`, and from the spec for as long as that file is not on main (T-137).

**Not begun:** the tests for the moves, the effects (`Tools/effects/vex`; an enemy's Afterimage filled with a hard red edge, one's own thin and pale, R134), the film.

## Next step

1. Judge on `body2`. If 7 and 7: the body is done.
2. Repair the failing clips, write `rig.json` again from the finished body (`measure.py game.pkl`), look at each move (`moves.py look`).
3. Tests, effects, film, in the way of `Tools/animation/braum` and `Tools/effects/braum`.
