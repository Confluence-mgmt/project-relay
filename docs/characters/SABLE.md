# Sable

T-140. Scripts: `Tools/characters/sable`. Pictures and the finished files stay outside the repo.

## Who she is

She broke the prism that held the light of an eclipse, and now she decides where the light falls. One sign carries everything: **the triangle.**

| Sign | Shows |
|---|---|
| A stiff mantle, pale at the shoulders, deep violet at the hem, as wide at the ground as she can reach | The tall triangle of SPEC 36. The ground is hers, and the mantle stands on it like a tent |
| Two pointed shoulder wings and a high collar that opens behind her head | From above the head lies in a dark frame. The eye goes there first |
| A broken prism as long as her forearm. It floats beside her left hand and opens in three shards when she casts | Her weapon. Closed it is quiet, open it glows. Every ability starts with how it opens |
| A white ray drawn down over her left eye that comes out below as three thin coloured ones | What a prism does with light. The mark of the day it broke |
| Silver hair cut to a sharp wedge | A third triangle, round the face |

## Why nobody takes her for another

| Hero | Outline from above | Colour |
|---|---|---|
| Jinwoo | A man and two great fists | Red, black, skin |
| Braum | A square and an axe | Blue, steel, orange beard |
| Kite | A long bow across a slim body | Saffron, copper |
| **Sable** | **A wide triangle with a floating crystal beside it** | **Violet and pale lilac, magenta light** |
| Vex (T-141), Mira (T-142) | Low with two blades; a staff and round beads | Not violet. No triangles |

- Nothing is taken from another game's hero. No hat, no staff, no book, no orb.

**Her two trees, planned on the body** (`docs/design/TREES.md`): Flood is wide, the prism opens flat like a flower and the hem glows. Lance is narrow, the shards close to one point.

## Rights (R104)

| Thing | Maker | Licence | In the repo |
|---|---|---|---|
| Free body, shape targets, weights | MakeHuman, fetched by `Tools/characters/setup.sh` | CC0. The makers' own words are in [IN-THE-REPO.md](../assets/IN-THE-REPO.md) | No |
| Clothes, hair, prism, paint, face, poses | Ours | Ours | Scripts only |

## Where she stands (25 December 2026, the project is paused)

| Part | State |
|---|---|
| Body | Stands, 1.91 m to the tip of the collar. One material, 2048 texture. 12 of 13 gates pass. She is 96 pixels tall from the game camera, the limit is 95 |
| Moves | First version: idle, run, basic attack (standing and walking in 8 directions), Q, W, W hit, E, R, stun, death, victory. The checks and 14 tests pass. Only single pictures were looked at, no film, and no judge has seen them |
| Effects | **Not begun.** `Tools/effects/sable` does not exist |
| Film | Not begun |
| Ticket point 1 (7 and 7 from a blind judge) | **Half met:** 7 at game size, 5 close up |

Kept outside the repo, in `/home/claude/keep/sable`: the judge's pictures (1 to 3), the sculpt, the finished files in `game`, single pictures of each move in `moves`.

## The blind judge, round 1

| Game size | Close up | Silhouette | Colours | Same game as the others |
|---:|---:|---:|---:|---:|
| 7 | 5 | 7 | 6 | 6 |

"She separates from the others at once; light and prisms do not come across."

## Open, in this order. Nothing here is done yet

**First of all, before any public picture:**

- The triangle with split colours on her mantle recalls a famous album cover, The Dark Side of the Moon by Pink Floyd. Redraw that emblem as something of our own. It is painted in `finish.py`
  ("the sign on her back"). The mark on her face, a white ray that comes out as three coloured ones, plays on the same idea: look at it in the same step.
- The whole recalls Storm from X-Men: dark skin, white hair, big cape. Move away from it with the shape of the hair, metal and pose.

**Then:**

1. **Crystal:** tilted 35 to 45 degrees towards the camera, about 25% larger, core nearly white, faces mid pink, back faces dark violet, no squiggles and no outline, floating a hand's width
   clear of the palm, one short split of light. The moves must be checked again after that: the prism is measured against her body and hands.
2. **Hair:** 8 to 10 tapered locks of different width, parting closed, grooves 70% weaker, the purple fades over the last third.
3. **Neck and shoulders:** the ragged black and white texture at the collar is a fault. The collar runs into the shoulder pieces, their inner ends taper under it. The sleeves go on to the shoulder.
4. **Materials:** aged silver or pale gold on belt, bodice frame and shoulder rims, about 10% of her surface. Bodice and upper arms 25% darker. Pure white only on the rim of the collar and the front panel.
5. **Pose and cape:** hips lower, body turned 20 to 25 degrees, crystal hand forward, the other back. Cape about 20% narrower, its front edging half as bright, because it reads as two swords.
6. Face marks follow the skin. Hip pieces must not stop in mid-air. One pixel less tall for the gate, for example a lower collar.

**After the body:**

7. The moves on the new body: `moves.py body`, `check`, the tests, then look at them. Seen in single pictures, not mended: the mantle bunches behind her when she bends in E and R, and its silver edge then hangs alone as a line.
8. Effects for each ability, then the film beside Jinwoo and Braum. An enemy's area is a filled field with a hard red edge, one's own is thin and pale (R134). Everyone sees her areas from the press on (R140).
   Sizes and ticks stand in `motion.RULES`: strip 8 by 1.6 m, breaks on tick 17. Glyph 2.5 m round for 90 ticks from tick 6. Eclipse 4 m round, strikes on tick 27.
9. `.github/workflows/check.yml` names each hero's tests one by one. Hers are not in it, and that file is not this ticket's.
10. When T-136 is on main, the moves read her kit by themselves. Until then SPEC.md, whose numbers are the same today (compared on 25 December).

## Run it

    Tools/animation/setup.sh ; Tools/characters/setup.sh                          # once
    P="scripts/turn.sh --long <blender python> -I" ; S=Tools/characters/sable
    $P $S/make.py sculpt /tmp/sable-sculpt.pkl                                    # 20 seconds
    $P $S/make.py game /tmp/sable-sculpt.pkl /tmp/sable                           # game mesh, textures, FBX, 2 minutes.
    BESIDE=<Jinwoo>,<Braum>:braum $P $S/show.py /tmp/sable game /tmp/game.png 560 300 24          # full, quarter, side, back, face, face3 as well
    <blender python> -I Tools/animation/sable/moves.py body /tmp/sable            # after a change of her size: her skeleton for the moves
    python3 Tools/animation/sable/moves.py check
    python3 -m unittest discover Tools/animation/sable/tests                      # half a minute, no Blender
    python3 Tools/animation/sable/moves.py look sable_q x.jpg 3 6 17              # her finished files must lie in $RELAY_ANIM_HOME/assets/sable
