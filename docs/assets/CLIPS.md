# Every move and where it starts

We buy no animation packs. We start from free clips, then build the strong poses by hand.
Checked 22 December 2026. "By hand" means posed in Blender on our own skeleton.

## Free sources we may use in a game we sell

| Code | Source | Licence | What it gives us |
|---|---|---|---|
| **Q1** | [Quaternius library 1](https://quaternius.com/packs/universalanimationlibrary.html), free "Standard" part | CC0 | Jab, cross, sword attack, one-hand spell, roll, jump, hits, death, jog, sprint |
| **Q2** | [Quaternius library 2](https://quaternius.com/packs/universalanimationlibrary2.html), free part, 42 clips | CC0 | Hook, shield dash, shield hit, sword combo in three parts, sword dash, sword block, ninja jump, slide, knockback |
| **S** | [100STYLE](https://www.ianxmason.com/100style/) motion capture | CC BY 4.0, credit "The 100STYLE Dataset, Ian Mason" | **Walking while punching, kicking, chopping, shielding**, each forward, back and sideways, walk and slow jog. I opened 16 files: 60 frames a second, real walking punches. **None of them is a fast run**, see "How fast the clips really are" |
| **B** | [Blink free body](https://assetstore.unity.com/packages/package/228952) | Unity terms, account, AI rule applies | Left and right punch, bow shot, guard loop, stun loop, death, magic, eight-way run |
| **N** | N-hance bodies (Look A) | Unity terms, AI rule applies | 222 clips included with the body. The store page has no full list |
| **M** | [Mixamo](https://www.mixamo.com/) | Free for games, account, no sharing of raw files | Very wide choice. I could not open the library, so no clip names here |

**Do not use:** Ubisoft LAFAN1 (non-commercial, no changes), Bandai Namco motion sets (non-commercial), SFU motion (research only).
**Not confirmed:** CMU motion library (site down today), ActorCore and Rokoko free packs (licence not read).
Quaternius sells the rest of its two libraries (kick, dodge, bow, turns, eight-way jog). Price not seen. We can do without them.

## How fast the clips really are

Measured from the files on 22 December 2026: distance the hips travel in one second, middle value while he is moving.

| 100STYLE file | Real speed | Game speed needed |
|---|---:|---:|
| `Punch_FR`, "run" forward | **1.6 m/s** (fastest second 2.3) | Jinwoo 5.5 |
| `Punch_SR`, sideways | 1.3 m/s | 5.5 |
| `Punch_BR`, backward | 1.0 m/s | 5.5 |
| `Punch_FW`, walk | 0.7 m/s | |
| `Rushed_FR`, the fastest I measured | 2.1 m/s (fastest second 3.1) | Vex 5.8 |
| `Neutral_FR`, `ShieldedLeft_FR` | 1.3, 1.15 m/s | Kite 5.4, Braum 5.0 |

**What this means:** they are slow jogs. Playing `Punch_FR` 3.4 times faster would give about 8 steps a second, a cartoon
blur, or sliding feet. So 100STYLE gives the **style**: guard height, shoulders, lean, how the hips face one way while he
travels another. The **stride** starts from Q1 `Sprint` and `Jog_Fwd` and is made longer by hand, about 1.4 m a step at
4 steps a second. I have not measured the speed of the Q1 clips, because itch.io was closed to me. This counts for all six heroes.

## Jinwoo, complete

30 steps a second. Contact steps come from the spec and must not move. Legs and arms are separate layers, so he can run and punch.

| Move | Clips | Start from | What we build by hand |
|---|---:|---|---|
| Ready stance | 1 | S `Punch_ID` | Low, wide fighting stance, chin down, big fists forward. The key pose for everything else |
| Run: forward, back, left, right | 4 | S `Punch_FR`, `Punch_BR`, `Punch_SR` for style, Q1 `Sprint` for stride | Four clips that blend into eight directions, made for 5.5 m/s. Sash trailing |
| Turn left, turn right, stop | 3 | by hand | 2 to 4 step pivots |
| **Punch, left** (contact 6) | 1 | Q1 `Punch_Jab` | Turn it into a full straight: hip first, shoulder, then fist |
| **Punch, right** (contact 6) | 1 | Q1 `Punch_Cross` | Same, other side. They must alternate and flow into each other |
| **Q hit 1** (step 5) | 1 | Q1 `Punch_Jab`, lead hand | Upper body only. Fist snaps out in 2 steps |
| **Q hit 2** (step 14) | 1 | Q1 `Punch_Cross`, short | Opposite shoulder |
| **Q hit 3** (step 23) | 1 | Q2 `Melee_Hook` | Comes from the side, so it reads from above |
| **Q hit 4** (step 32) | 1 | Q1 `Punch_Jab`, body shot | Drops lower, coils for the last one |
| **Q hit 5, the big cross** (step 48) | 1 | Q1 `Punch_Cross` | Long wind-up from 35, full arm, hold 3 steps. Recover by 56 |
| **Q legs, moving** | - | the four run clips above, no new clip | He runs at his full 5.5 m/s (ruling R33). Legs follow the walking order, chest stays on the locked punch direction. The feet never stop: hips and shoulders sell the cross |
| **Q legs, standing still** | 1 | by hand | Only here do the feet plant, lead foot first, for the cross |
| Q, Asura version (4, 11, 18, 25, 37) | 5 | the five Q clips | Faster, looser, wide arcs |
| Q, Iron Fist (contact 20, or 11) | 2 | Q1 `Punch_Cross` | One huge compressed wind-up, then a single hit. Two lengths |
| **W, crossed-arm guard** (starts at step 0) | 1 | by hand, 2 key poses | Forearms crossed in front of the face, knees bent. Readable on the first frame |
| W, success | 1 | by hand | Arms burst open, fists light up |
| W, miss | 1 | by hand | Arms drop, short |
| **E, dash forward** (7 steps) | 1 | Q2 `Slide_Start` | Low and flat, one arm back |
| **E, dash back, left, right** | 3 | by hand from the same pose | Body keeps the facing it had before the dash, hips and feet show the direction |
| **R, rise** (step 6) | 1 | Q2 `NinjaJump_Start` | Deep crouch, then up |
| **R, full spin** (6 to 24) | 1 | by hand | 360 degrees, knees tucked. The game root does not spin |
| **R, kick** (24, release 27) | 1 | S `Kick_FW` for the leg line only | Full leg extension, hold 3 steps while the dragon leaves the heel |
| **R, land** (36, free at 45) | 1 | Q2 `NinjaJump_Land` | Three-point landing |
| **Hurt**, two versions | 2 | Q1 `Hit_Head`, `Hit_Chest` | Upper body only, 6 steps |
| **Stun** | 1 | by hand (B has a loop to compare) | Slow sway, arms hanging |
| Pushed back | 1 | Q2 `Knockback` | Trim |
| **Death** | 1 | Q1 `Death01` | Shorter, falls flat so the outline is clear from above |
| **Recall** (5 seconds) | 1 | S `Monk_ID` | Fist in palm, slow bow, red energy rising. Loops, can stop at any time |
| Revive | 1 | Q2 `LayToIdle` | Fast kip-up |
| **Victory** | 1 | by hand | One punch to the sky, tightens his hand wraps |

**Count, adding up the Clips column: 42 clips.** 29 start from a free clip, 13 are by hand.
The guard, the back and side dashes, the spin and the victory pose have no good free start.

**E and facing.** The dash goes toward the cursor (SPEC 12). If the body also turned to the cursor, every dash would be a
forward dash and the other three would never play. So the picture keeps the facing he had before the dash, and the travel
direction against that facing picks the clip. This is looks only. In the match itself
every cast, E too, turns his real facing to the aim (`CastingStage.cs`). So the picture must remember the facing from just
before the dash, and turn back to the real one as the dash ends. That matters: a guard only covers the real front.

## Braum

His basic is **Shield bash** (SPEC 37). He carries a big square shield and no sword.

| Move | Start from |
|---|---|
| Stance | S `ShieldedLeft` idle |
| Run | S `ShieldedLeft_FR` for style, Jinwoo's stride, heavier |
| Turn and stop | Same clips as Jinwoo, shield arm on top |
| Basic 1, shield bash | Q2 `Shield_OneShot` |
| Basic 2, shield bash | By hand: backhand swing with the shield edge |
| Q, wide sweep | By hand: the shield swung flat through 110 degrees |
| W, brace, then walk at half speed (2.5 m/s) | Q2 `Idle_Shield` over a shortened run |
| W, block success | By hand: shield punches out, sparks |
| W, block miss | By hand: shield drops, short |
| E, shoulder charge (Vanguard: longer, same clip) | Q2 `Shield_Dash` |
| E, Warden rescue | Same clip as E, shield turned toward the friend on arrival |
| R, raise the wall | By hand: shield slammed into the ground |
| Recall | By hand: kneels behind the planted shield |
| Victory | By hand: lifts the shield overhead |

## Kite

| Move | Start from |
|---|---|
| Stance | S `Neutral` idle, bow arm by hand |
| Run | Jinwoo's stride, lighter, bow arm by hand |
| Turn and stop | Same clips as Jinwoo, bow arm on top |
| Two basic shots | By hand (B `Bow Shot` to compare) |
| Q, thin piercing shot | By hand, deeper draw |
| W, turn aside | S `SpinClock`, shortened |
| W, block success | By hand: finishes the spin, steps off fast |
| W, block miss | By hand: half spin, stops |
| E, vault, eight directions | Q2 `NinjaJump_Start` and `NinjaJump_Land`, legs folded |
| E, Scout: leaves a beacon | Same clip as E, plus one hand dropping the beacon at take-off, by hand |
| E, Hunter: vault at an enemy | Same clip as E, longer and lower, lands with an arrow already drawn, by hand |
| R, 0.8 second aim, then fire | By hand: kneels, long draw, strong recoil |
| Recall | By hand: rests the bow, checks the string |
| Victory | By hand: spins an arrow, puts it away |

## Sable

| Move | Start from |
|---|---|
| Stance | S `GracefulArms_ID` |
| Run | S `GracefulArms_FR` for the arms, Jinwoo's stride hidden by the robe |
| Turn and stop | Same clips as Jinwoo, robe settles late |
| Two basic bolts | Q1 `Spell_OneHanded_Shoot`, left and right |
| Q, tear a strip | By hand: both hands pull apart |
| W, ward | By hand: prism snaps to the front |
| W, block success | By hand: prism flares, hand pushes out |
| W, block miss | By hand: prism drops back |
| E, place glyph | Q1 `Spell_OneHanded_Enter`, then a downward press |
| E, Scribe: wall | Same clip as E, ends with a lift instead of a press, by hand |
| E, Spark: mine | Same clip as E, ends with a flick, by hand |
| R, 0.9 second warning circle | By hand: arms rise, then close |
| Recall | By hand: prism circles, eyes closed |
| Victory | By hand: closes the prism in one fist |

## Vex

| Move | Start from |
|---|---|
| Stance | S `Crouched` idle |
| Run | S `Rushed_FR` for style, Jinwoo's stride, low, arms back |
| Turn and stop | Same clips as Jinwoo, lower |
| Two basic cuts | Q2 `Sword_Regular_A`, `Sword_Regular_B`, shortened, one per hand |
| Q, two cuts (steps 5 and 14) | Same clips as the basics, crossing the body |
| W, parry | Q2 `Sword_Block`, blades crossed |
| W, block success | By hand: blades snap apart |
| W, block miss | By hand: blades slide down |
| E, dash through | Q2 `Sword_Dash` |
| E, Shade: return to the start (8 steps) | By hand: pulled backward along the line, still facing the enemy |
| E, Blade: spends the mark | Same clip as E, harder follow-through |
| R, replay the line | Q2 `Sword_Dash`, longer pose. The after-image does the work |
| Recall | By hand: crouches, wraps the scarf |
| Victory | By hand: spins both blades, sheathes them |

## Mira

| Move | Start from |
|---|---|
| Stance | S `Proud` idle, staff arm by hand |
| Run | S `Proud_FR` for style, Jinwoo's stride, staff arm by hand |
| Turn and stop | Same clips as Jinwoo, staff arm on top |
| Two basic bolts | Q1 `Spell_OneHanded_Shoot` with the staff, plus one staff swing by hand |
| Q, piercing bolt | By hand: staff thrust |
| W, block | By hand: staff held across |
| W, block success | By hand: staff rings, she stands taller |
| W, block miss | By hand: staff lowers |
| E, plant beacon | Q2 `Plant_Seed` for the reach down |
| E, swap to the beacon | By hand: folds in, opens out at the beacon |
| E, Guide: a friend teleports | Mira: by hand, beckons with the staff. The friend: same clip as the swap, on every hero |
| E, Chorus: heal burst | By hand: staff struck once on the ground, free arm opens |
| R, healing field | By hand: staff raised, then planted |
| Recall | By hand: staff upright, beads circle |
| Victory | By hand: turns the staff once, small bow |

**Shared by all five:** hurt, stun, knockback, death and revive are the same clips as Jinwoo's, with a new pose on top.
Each hero keeps **their own** stance, run, recall and victory. That is what makes six heroes and not one.

## Creatures

Look A creatures come with their own clips, no extra cost: wolf 30, turtle 25, whelp 25, golem 32 (attacks, stun, roar, death).
By hand: the Smith's aim, strike, stagger and kneel. Structures break with simple keyframes.

## How to get the League feel for free

- Fast into the hit (2 to 3 steps), hold the hit pose, slow out. Motion capture alone looks soft and must be sharpened.
- Exaggerate: judge every pose as a black shape, from our camera, at 75 pixels.
- Legs and arms on separate layers, so nobody freezes while attacking.
- The player always wins over the animation: movement may cut the end of any clip.
- Test bench: render each clip from the game camera into one picture strip with the contact step marked. No game needed.

**Start here:** Quaternius body, Q1 jab, cross and sprint, S `Punch_FR` as the style guide. Build Q first, running at 5.5 m/s.
It proves the whole method at no cost.
