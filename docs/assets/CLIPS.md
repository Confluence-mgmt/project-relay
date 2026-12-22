# Every move and where it starts

We buy no animation packs. We start from free clips, then build the strong poses by hand.
Checked 22 December 2026. "By hand" means posed in Blender on our own skeleton.

## Free sources we may use in a game we sell

| Code | Source | Licence | What it gives us |
|---|---|---|---|
| **Q1** | [Quaternius library 1](https://quaternius.com/packs/universalanimationlibrary.html), free "Standard" part | CC0 | Jab, cross, sword attack, one-hand spell, roll, jump, hits, death, jog, sprint |
| **Q2** | [Quaternius library 2](https://quaternius.com/packs/universalanimationlibrary2.html), free part, 42 clips | CC0 | Hook, shield dash, shield hit, sword combo in three parts, sword dash, sword block, ninja jump, slide, knockback |
| **S** | [100STYLE](https://www.ianxmason.com/100style/) motion capture | CC BY 4.0, credit "The 100STYLE Dataset, Ian Mason" | **Walking while punching, kicking, chopping, shielding**, each forward, back and sideways, walk and run. Downloaded and checked: 60 frames a second, real walking punches |
| **B** | [Blink free body](https://assetstore.unity.com/packages/package/228952) | Unity terms, account, AI rule applies | Left and right punch, bow shot, guard loop, stun loop, death, magic, eight-way run |
| **N** | N-hance bodies (Look A) | Unity terms, AI rule applies | 222 clips included with the body. The store page has no full list |
| **M** | [Mixamo](https://www.mixamo.com/) | Free for games, account, no sharing of raw files | Very wide choice. I could not open the library, so no clip names here |

**Do not use:** Ubisoft LAFAN1 (non-commercial, no changes), Bandai Namco motion sets (non-commercial), SFU motion (research only).
**Not confirmed:** CMU motion library (site down today), ActorCore and Rokoko free packs (licence not read).
Quaternius sells the rest of its two libraries (kick, dodge, bow, turns, eight-way jog). Price not seen. We can do without them.

## Jinwoo, complete

30 steps a second. Contact steps come from the spec and must not move. Legs and arms are separate layers, so he can walk.

| Move | Start from | What we build by hand |
|---|---|---|
| Ready stance | S `Punch_ID` | Low, wide fighting stance, chin down, big fists forward. The key pose for everything else |
| Run, eight directions | S `Punch` run files (FR, BR, SR) | Lean into it, shorter loop, sash trailing. Smooth start and stop |
| Turn, stop | by hand | 2 to 4 step pivots |
| **Punch, left** (contact 6) | Q1 `Punch_Jab` | Turn it into a full straight: hip first, shoulder, then fist |
| **Punch, right** (contact 6) | Q1 `Punch_Cross` | Same, other side. They must alternate and flow into each other |
| **Q hit 1** (step 5) | Q1 `Punch_Jab`, lead hand | Upper body only. Fist snaps out in 2 steps |
| **Q hit 2** (step 14) | Q1 `Punch_Cross`, short | Opposite shoulder |
| **Q hit 3** (step 23) | Q2 `Melee_Hook` | Comes from the side, so it reads from above |
| **Q hit 4** (step 32) | Q1 `Punch_Jab`, body shot | Drops lower, coils for the last one |
| **Q hit 5, the big cross** (step 48) | Q1 `Punch_Cross` | Long wind-up from 35, planted lead foot, full arm, hold 3 steps. Recover by 56 |
| **Q legs while walking** | S `Punch_FW`, `Punch_BW`, `Punch_SW` | Fighting shuffle under the punches. For the last cross, the feet settle for a moment but he keeps moving |
| Q, Asura version (4, 11, 18, 25, 37) | same five | Faster, looser, wide arcs |
| Q, Iron Fist (contact 20, or 11) | Q1 `Punch_Cross` | One huge compressed wind-up, then a single hit |
| **W, crossed-arm guard** (starts at step 0) | by hand, 2 key poses | Forearms crossed in front of the face, knees bent. Readable on the first frame |
| W, success | by hand | Arms burst open, fists light up |
| W, miss | by hand | Arms drop, short |
| **E, dash forward** (7 steps) | Q2 `Slide_Start` | Low and flat, one arm back |
| **E, dash back, left, right** | by hand from the same pose | Three more. Body faces the cursor, hips and feet show direction |
| **R, rise** (step 6) | Q2 `NinjaJump_Start` | Deep crouch, then up |
| **R, full spin** (6 to 24) | by hand | 360 degrees, knees tucked. The game root does not spin |
| **R, kick** (24, release 27) | S `Kick_FW` for the leg line only | Full leg extension, hold 3 steps while the dragon leaves the heel |
| **R, land** (36, free at 45) | Q2 `NinjaJump_Land` | Three-point landing |
| **Hurt** | Q1 `Hit_Head`, `Hit_Chest` | Upper body only, 6 steps |
| **Stun** | by hand (B has a loop to compare) | Slow sway, arms hanging |
| Pushed back | Q2 `Knockback` | Trim |
| **Death** | Q1 `Death01` | Shorter, falls flat so the outline is clear from above |
| **Recall** (5 seconds) | S `Monk_ID` | Fist in palm, slow bow, red energy rising. Loops, can stop at any time |
| Revive | Q2 `LayToIdle` | Fast kip-up |
| **Victory** | by hand | One punch to the sky, tightens his hand wraps |

**Count:** about 34 clips. About 16 start from a free clip, 18 are mostly by hand.
The guard, the sideways dashes, the spin and the victory pose have no good free start.

## Braum

| Move | Start from |
|---|---|
| Stance, run | S `ShieldedLeft` |
| Two basic hits | Q2 `Sword_Regular_A`, `Sword_Regular_B` |
| Q, wide sweep | Q2 `Sword_Regular_C`, widened to 110 degrees |
| W, brace, walking slowly | Q2 `Idle_Shield` over S `ShieldedLeft_FW` |
| E, shoulder charge, and rescue version | Q2 `Shield_Dash`. For the rescue, turn the shield toward the friend |
| R, raise the wall | By hand: shield slammed into the ground |

## Kite

| Move | Start from |
|---|---|
| Stance, run with bow | S `Neutral`, bow arm by hand |
| Two basic shots | By hand (B `Bow Shot` to compare) |
| Q, thin piercing shot | By hand, deeper draw |
| W, turn aside | S `SpinClock`, shortened |
| E, vault, eight directions | Q2 `NinjaJump_Start` and `NinjaJump_Land`, legs folded |
| R, 0.8 second aim, then fire | By hand: kneels, long draw, strong recoil |

## Sable

| Move | Start from |
|---|---|
| Stance, glide | S `GracefulArms` |
| Two basic bolts | Q1 `Spell_OneHanded_Shoot`, left and right |
| Q, tear a strip | By hand: both hands pull apart |
| W, ward | By hand: prism snaps to the front |
| E, place glyph, wall or mine | Q1 `Spell_OneHanded_Enter`, then a downward press |
| R, 0.9 second warning circle | By hand: arms rise, then close |

## Vex

| Move | Start from |
|---|---|
| Stance, run | S `Crouched`, S `Rushed` |
| Two basic cuts | Q2 `Sword_Regular_A`, `Sword_Regular_B`, shortened, one per hand |
| Q, two cuts (steps 5 and 14) | Same clips, crossing the body |
| W, parry | Q2 `Sword_Block`, blades crossed |
| E, dash through | Q2 `Sword_Dash` |
| R, replay the line | Q2 `Sword_Dash`, longer pose. The after-image does the work |

## Mira

| Move | Start from |
|---|---|
| Stance, walk | S `Proud`, staff arm by hand |
| Two basic bolts | Q1 `Spell_OneHanded_Shoot` with the staff, plus one staff swing by hand |
| Q, piercing bolt | By hand: staff thrust |
| W, block | By hand: staff held across |
| E, plant beacon, then swap | Q2 `Plant_Seed` for the reach down, swap by hand |
| R, healing field | By hand: staff raised, then planted |

**Shared by all five:** hurt, stun, knockback, death, revive use Jinwoo's clips with a new pose on top.
Each hero needs **their own** stance, run, recall and victory. That is what makes six heroes and not one.

## Creatures

Look A creatures come with their own clips, no extra cost: wolf 30, turtle 25, whelp 25, golem 32 (attacks, stun, roar, death).
By hand: the Smith's aim, strike, stagger and kneel. Structures break with simple keyframes.

## How to get the League feel for free

- Fast into the hit (2 to 3 steps), hold the hit pose, slow out. Motion capture alone looks soft and must be sharpened.
- Exaggerate: judge every pose as a black shape, from our camera, at 75 pixels.
- Legs and arms on separate layers, so nobody freezes while attacking.
- The player always wins over the animation: movement may cut the end of any clip.
- Test bench: render each clip from the game camera into one picture strip with the contact step marked. No game needed.

**Start here:** Quaternius body, Q1 jab and cross, S walking legs. Build Q first. It proves the whole method at no cost.
