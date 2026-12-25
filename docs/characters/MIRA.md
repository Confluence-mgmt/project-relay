# Mira

T-142. Scripts: `Tools/characters/mira`. Pictures and the finished files stay outside the repo.

## Who she is

The keeper of a bell. What she does rings outwards: a bolt, a block, a beacon, a field with three beats. So one idea carries the body:
**everything on her is a circle.**

| Sign | Shows |
|---|---|
| Ring staff, 2.4 m, with a bronze bell that hangs free in the ring | Her weapon and the source of every ability. It is the largest ring in the match |
| Eight bronze beads that orbit her | The ring staff and beads of SPEC 36. They leave the orbit when she casts: they aim, they guard, they mark the ground |
| A round cape in pearl white with a jade edge | From above it is a disc with her dark head in the middle. Nobody else has that |
| A hoop of dark braid that stands up behind her head | The circle again, close up and from the front |
| Wide sleeves, a coat to the ankles, open in front | Bells of cloth. They ring after every move |

- Upright and calm. The others crouch, lean or bend a bow. She stands straight and lets the staff do the work.
- Dark skin, pale jade eyes, a ring of bronze paint on the brow. 1.86 m, Jinwoo has 1.92.

**Why nobody mistakes her:**

| Beside | He or she is | She is |
|---|---|---|
| Jinwoo | Red on black, bare arms, two huge fists, low | White, covered, upright |
| Braum | Blue and steel, a square | White and bronze, a circle |
| Kite | Saffron and rust, a drawn bow, ragged feathers, copper hair | White and jade, smooth round edges, dark hair. No ivory next to saffron, no feather anywhere |
| Sable | Violet and silver, a triangle that is wide at the ground, a broken prism | Widest at the shoulders and the ring, whole circles, warm bronze |
| Vex | Low, twin blades, scarf | The tallest shape in the match |

**Her two trees, planned on the body:**

- **Healer:** the three small bells on her left hip.
- **Battlemage:** three of the eight beads carry a line of light. One for each charge, the third bursts.

**Not another game's:** the ringed staff is an old monk's staff, the bell in it is ours. No tall hat, no cross, no crown, no wings, no halo of light.

## Colours

Pearl white first, bright jade second, bronze for all metal, dark pine legs and gloves. Her light is pale jade.
White goes to the top and dark to the feet, so the eye goes to her head.

## Rights (R104)

| Thing | Maker | Licence, in the maker's own words | In the repo |
|---|---|---|---|
| Free body, shape targets, weights | MakeHuman, fetched by `Tools/characters/setup.sh` | CC0. The makers' own words are in [IN-THE-REPO.md](../assets/IN-THE-REPO.md) | No |
| Clothes, staff, bell, beads, hair, paint, face, poses | Ours | Ours | Scripts only |

The closing of the hands and the laying of a boot follow Kite's scripts (T-108), which are ours too.
Looked at and not used: the clerics and priestesses in `docs/assets/FREE-HEROES.md` (posed, too heavy, or made by a generator).

## Where this stands (paused 25 December 2026)

No pull request yet. The finished files and the pictures the judge saw are in `/home/claude/keep/mira` (`game` has the mesh and textures). They can be made again
with `Tools/characters/mira/make.py`, about two minutes on GitHub's machine.

**The blind judge, first round.** Wanted: 7 at game size and 7 close up. Not reached.

| Game size | Close up | Silhouette | Colours | Same game as the others |
|---:|---:|---:|---:|---:|
| 6.5 | 5.5 | 7 | 7 | 6 |

Told apart in under half a second. Nothing copied. The nearest is Karma from League, so never put floating rings behind her back.

**What the judge wants changed, in this order:**

1. **A living pose** instead of the symmetrical stand: weight on one leg, hips and shoulders 10 to 15 degrees against each other, the staff pushed forward,
   the free hand at chest height, the chin up about 10 degrees so that the face catches light. At game size she reads as a monk or bishop, not as a woman.
2. **Skirt:** the grey smudge on the back above the emblem was the worst fault. **Still there.** It is not paint: it is the
   shadow an orbiting bead throws on the coat. Two changes of the paint did nothing, and in the guard pose, where the beads stand elsewhere, the same mesh is clean. So the
   cure is with the beads (point 4): further out, fewer, or without a shadow of their own. The faint mark on the cape is paint, from the braid that touches it. Then 5 to 7 deep folds, an uneven, swinging hem, and undistorted circles on it.
3. **Cape:** break the empty white, 10 to 15% darker, a yoke in jade (no teal) or bronze over the top third, shoulders about 10% narrower, the waist visible.
4. **Orbiting beads:** four larger ones instead of eight, 30 to 40% larger, clearly bells, a stronger mint glow, clear of ring and face. The staff's bell about 30% larger.
   `BEADS` is in `Tools/characters/mira/rig.py` and in `Tools/animation/mira/motion.py`. "Eight" is also in the pictures of the field and the clock of the beacon.
5. **Head and hands** 10 to 12% larger, braids that grow from the skin instead of a sawtooth edge, the face about 15% brighter, fingers apart, boots with cuff, sole and trim.

**Moves** (`Tools/animation/mira`): every move is there, also the walk of the basic bolt to eight sides and both halves of the second press of E. All 22 pass
`moves.py check` (25 December).
`moves.py look` draws them in seconds. The ticks come from SPEC until `MiraKit.cs` is on main (T-138), then from the kit. Tried against the kit on
`claude/T-138-mira`: it is read, and every number is the same as in SPEC.

**Effects** (`Tools/effects/mira`): drawn and planned, never yet seen over a move. `pictures.py` has 27 sheets, `mira.toml` the timing, `play.py` the player, `beacon.py` the mesh of the beacon.
The table builds from the rules and every sheet it names exists. An enemy's field is filled with a hard red edge, a friend's is a thin pale ring (R134).

**Open, after the judge's list:**

- [ ] Tests for moves and effects, as Braum has them. There are none yet
- [ ] `film.py`: Mira beside Jinwoo and Braum from the game camera, once as a friend and once as an enemy. The one on `claude/T-108-kite` is the nearest pattern
- [ ] `motion.py` reads her row in the table of stats by place, not by name. Do it as `stats()` in `Tools/animation/braum/motion.py` does
- [ ] The thigh still shows through the coat for a moment in E (tick 6 to 9) and in the run
- [ ] A dark notch where cape and left sleeve meet, seen from behind
- [ ] README for moves and effects, `scripts/ci.sh`, pull request
