# Trees that give and take

Answers point 2 of `docs/VISION.md` (T-062, 22 December 2026). Numbers here replace the skill trees of `SPEC.md` 13, 14, 15 and 37.

## For Michael: two minutes

At 02:00 you choose **who your hero is** in this match. At 06:00 you choose one of two upgrades for that tree. Every tree gives you something
and takes something away, and you should feel both. Nothing here is built yet. Say yes, or tell us which line to change.

| Hero | Tree | A player says | You get | You pay |
|---|---|---|---|---|
| **Jinwoo** | **Asura** | "If all my fists land, you are dead." | Faster fists. If the first four all hit, the last punch hits more than twice as hard | Less health. One block or one step aside and the big punch is gone |
| | **Iron Body** | "Every punch makes me harder to kill." | Each hit is a layer of iron: 4% less damage taken, up to 20%. A little more health | Weaker fists, and the Dragon Kick no longer finishes people off |
| **Braum** | **Hammer** | "Leave me alone with him." | Sweep becomes one heavy blow. Block a hero's hit, and it is ready again at once | Less health, no slow, hits only what is right in front, no cover after the block |
| | **Vanguard** | "I go in first, follow me." | His charge reaches much further | Less health, and no cover once he is in |
| | **Warden** | "Nobody touches my friend." | He leaps to a friend, shields him and takes the next blow for him. A little more health | He cannot charge or stun any more. Alone he is weak |
| **Kite** | **Hunter** | "Catch me if you can." | Every arrow that hits brings the leap back sooner, and after a leap the next arrow is ready | Shorter reach, so Kite has to come closer |
| | **Longbow** | "You will not even get near." | Reaches 1.5 m further and hits harder | Shoots slower, leaps shorter, and arrows are weak up close |
| **Sable** | **Flood** | "This whole place is mine." | Everything gets wide: the strip, the slow field, the ultimate | Each hit does less |
| | **Needle** | "You. Only you." | One thin, hard shot, and a trap that holds one enemy | Can be blocked, does nothing to minions, small ultimate |
| **Vex** | **Shade** | "In, hit, gone." | One second after the leap Vex is back where it began | The leap hits much weaker |
| | **Blade** | "In. One of us dies." | The leap hits nearly twice as hard, and a kill makes it ready again | Less health, no way back, blocking no longer shakes off slows |
| **Mira** | **Tempest** | "I am the danger." | Hard bolts, a burst where she leaves, a deadly field | Heals nobody, not even herself |
| | **Chorus** | "Stay close to me and you live." | Strong heals for the team | Weak bolts, and no more swapping places to escape |
| | **Guide** | "Step in, I will bring you there." | A friend can jump to her beacon from far away | Her bolts no longer heal, and she cannot use the beacon herself |

**Why two or three?** As many as the hero has jobs. Braum and Mira have three because some of their jobs need friends beside them. With only
those, whoever stands alone in a lane would have no real choice.

**What makes it a decision.** The tree is a bet: everyone picks in secret, and all see it at 02:15. The upgrade is the answer: at 06:00 you know
what the others are, and each upgrade is good against something else.

**What our tests say.** In over a million short fights between simple bots, no tree of Jinwoo, Braum or Kite beat everyone:

- Asura beats Iron Body, and does better against a running archer. Iron Body does better against two of Braum's three trees and in most team fights.
- Alone, Hunter beats Jinwoo and Braum, and Longbow mostly loses to them. With friends in front, Longbow is the better one.
- Sable, Vex and Mira do not exist in the game yet. **Their trees are only thought through.** Bots are not people either.

**Only your taste can answer these three:**

1. **How fragile should Asura feel?** We gave him 1,050 health against 1,250 for Iron Body. Another 50 less already changes a lot (see "What we learned").
2. **Iron Body gives up the finishing kick.** Is that right for him, or does Jinwoo without it feel wrong?
3. **The names.** Asura comes from the spec, and Lost Ark's Breaker has an "Asura's Path" too. Keep it, or do you want our own word?

---

## For builders

### The rules for every tree

1. A tree changes **a few buttons**, never all, and at most the health besides. The price can be felt in the first fight after 02:15.
2. The trees of a hero serve **different jobs**, and at least one works alone. That one stands **left**, because left is taken when the time is up.
3. An upgrade is never only "more damage". It answers something: runners, blockers, stuns, burst.
4. The enemy sees the tree on the body and in Tab, and knows from it what to do.
5. Chain, layers and "leap back sooner" count **hits on heroes only**, so a tree never pays in farm.

### How it works in a match

Times in ticks at 30 a second, shares in basis points (bp). Everything not named stays as in the base kit.

| Moment | Rule | Why |
|---|---|---|
| 02:00 to 02:15, 06:00 to 06:15 | Pick with 1, 2, 3 (upgrade 1, 2) or click. Final, and secret from the enemy. Your own team sees it at once | Otherwise whoever waits longest wins the choice |
| 02:15 and 06:15 | All picks take effect and are shown to all. Who is in a cast changes after it, as in R29. No pick: left | One clear moment for six players |
| Max HP changes | Keep the same share of HP, rounded up. Rank HP (40 each) comes on top as before. A dead hero stays dead | A pick must never heal or kill |
| Cooldowns | `CooldownCarry` as built in T-043 | |
| Shots and zones already out | Keep their old numbers | SPEC 15 |

### Jinwoo: fighter or bruiser

Base for comparison: 1,200 HP, Hundred Fists 4 x 55 + 200 = 420.

| | Iron Body (left) | Asura (right) |
|---|---|---|
| Max HP | **1,250** | **1,050** |
| Q hits | ticks 5, 14, 23, 32, cross on 48, free on 57, as base | 4, 11, 18, 25, cross on **37**, free on **45** |
| Q damage | 4 x **40** + **100** = 260 | 4 x 55 + **160** = 380. If all four jabs hurt a hero, the cross does **440** to him, 660 in all |
| New rule | **Layers**: each basic or Q hit that hurts a hero gives 1, at most **5**, each **400 bp** less damage taken. All fall off **120 ticks** after the last hit | **Chain**: counted for each hero and cast. A blocked or missed jab breaks it. A shield does not |
| R | 300, **finishes nobody** | base: 300, and finishes below 15% |
| Upgrade 1 | **Mountain**: with 5 layers, slows, stuns and pushes do nothing to him. *Against control* | **Lunge**: the cross reaches **4.7 m** (3.2). *Against runners* |
| Upgrade 2 | **Reversal**: a perfect block of a hero's hit gives all 5 layers at once. *Against burst* | **Unbroken**: with exactly one jab missing, the cross still does **300**. *Against blockers* |
| How to beat it | Walk away for 4 s, or fight from range. Hit him before the layers are up | Block one jab, leave the cone for one jab, stun him before tick 37 |
| What is seen | gold plates on the forearms, one for each layer | split red streaks, brighter with each jab, dark when the chain breaks |
| Camps | on paper a sixth slower (110 instead of 133 damage a second). Part of the price | as fast as today |

The spec's Iron Fist (one strike of 370) goes. With the full bonus from a block (+40%) a whole chain does 924. That is the ceiling: a healthy Kite at rank 1 has 1,020.

### Braum: duelist, opener, protector

Base: 1,500 HP, Sweep 155 in 110 degrees with a slow, Brace 35% less from the front, Shoulder 4 m, 100, stun 15 ticks. R71 and R72 count.

| | Hammer (left) | Vanguard (middle) | Warden (right) |
|---|---|---|---|
| Max HP | **1,350** | **1,350** | **1,600** |
| Q | **195** in a cone of **50** degrees, 3.2 m, no slow. Camps 14,300 bp, so he clears them as before | base | base |
| W | Perfect block only, **no brace**, no slowed walk. A blocked hero's hit makes **Q ready at once** | Perfect block only, **no brace** | base |
| E | base | **5.5 m**, still 9 ticks of travel, 100, stun 15 | **Rescue**: up to 6 m to a friend in at most 9 ticks, ends beside him, no damage, no stun. If he is within 2 m then: shield **250** for 60 ticks, and the next blockable hit on him in that time is blocked. Cooldown 360 |
| Upgrade 1 | **Breaker**: Q goes through a guard with **3,300 bp** of its damage, uses it up, and the blocker gets no reward. *Against blockers* | **Impact**: stun **19** ticks. *For a kill* | **Escort**: the friend also runs **40%** faster for 60 ticks. *Against melee* |
| Upgrade 2 | **Counterblow**: a Q started within 60 ticks of a perfect block stuns for **15** ticks. *Against those who hit and run* | **Rally**: he and friends within 4 m run **40%** faster for 60 ticks after a charge that hits. *For a team without reach* | **Anchor**: Braum gets a shield of **200** for 60 ticks too. *Against area damage* |
| How to beat it | Stand beside him, not in front. Do not feed his block with small hits | Block the charge: he stands among you without cover | Strike when the leap is gone (12 s), or go for his other friend |
| What is seen | shield held by the rim like a hammer | shield low and forward, dust trail | shield high, light on the friend he can reach |

### Kite: hunter or longbow

Base: 980 HP, arrow 76 at 7 m every 26 ticks, Vault 3.8 m and then one arrow with 1 m more.

| | Hunter (left) | Longbow (right) |
|---|---|---|
| Arrow | 76 at **6.5 m**, every 26 ticks | **92** at **8.5 m**, every **35** ticks, windup **9** (6). To targets within **3.5 m** only **7,000 bp** |
| Q | base, 10 m | **13 m** |
| E | 3.8 m, no longer reach. **Next arrow ready at once**. Each arrow that hurts a hero takes **60 ticks** off the running cooldown | **3.0 m**, no longer reach |
| Upgrade 1 | **Twin Arrow**: the arrow after a leap brings a second one for **38**. A guard stops only one. *Against blockers* | **Nail**: the first hero hit by Q is **30%** slower for 30 ticks. *Against archers and in teams* |
| Upgrade 2 | **Tailwind**: a leap gives **40%** more speed for 53 ticks. *Against melee* | **Close Quarters**: weak only within **2.0 m**. *Against melee* |
| How to beat it | Block arrows so the leap stays away, come from two sides | Get close and stay close. One dash is enough |
| What is seen | short bow, light feet, green trail | a bow taller than Kite, long blue draw line |

The spec's Scout (a beacon that sees) is gone: it gave sight, and did not change how Kite fights.

### Sable, Vex, Mira: only thought through

No kit exists, so nothing here was played. The sizes follow the measured ones above. The ticket that builds the hero measures them and may change them.

| | Changes (base in brackets) | Upgrade 1 | Upgrade 2 | How to beat it |
|---|---|---|---|---|
| **Sable: Flood** (left) | Q 8 x **3.0 m** (1.6), **130** (165). E radius **3.5 m** (2.5). R radius **5 m** (4), **220** (260). Q and R cannot be blocked, as base | **Undertow**: who stands in the glyph when Q hits him is rooted 18 ticks | **Dam**: the glyph becomes a 3 m wall for 45 ticks (Rampart's placement rules), no slow | See the ground light up and leave. A single target hardly feels it |
| **Sable: Needle** (right) | Q is a shot: windup 9, 10 m, 0.6 m wide, 22 m/s, **230** to the first hero, passes through minions and does nothing to them, **can be blocked**. E is a trap: radius 1.5 m, arms in 21 ticks, lasts 180, roots the first hero 21 ticks, no slow. R radius **2 m**, **380** | **Second Needle**: after a Q that touched a hero, blocked or not, one more for 115 within 60 ticks | **Long Needle**: 14 m, windup 15 | Block it, or push the lane: it clears nothing |
| **Vex: Shade** (left) | E **60** (100). Returns to the start 30 ticks after arrival, in 8 ticks, unless stunned or rooted | **Patience**: a second E chooses when, at the latest after 60 ticks | **Slip**: the return shakes off slows, and a root no longer stops it | Wait where the leap began |
| **Vex: Blade** (right) | HP **930** (1,080). E uses up the mark for **180** (100). If that hero dies within 90 ticks, E is ready. W no longer removes slows | **Arc**: the hit also marks the nearest other hero within 3 m | **Bleed**: E does 100, then 3 x 30 on ticks 30, 60, 90 that no block stops | Block the leap. Vex then stands in the middle of you |
| **Mira: Tempest** (left) | Q **175** (140), no healing. W heals nothing (70). A swap leaves a burst of **100** in 2 m where she stood. R **110** each second (75), no healing | **Backdraft**: the burst also slows 30% for 30 ticks | **Overload**: the first Q within 60 ticks of a swap goes through a guard with 5,000 bp | Long fights: she cannot heal. Wait at the beacon |
| **Mira: Chorus** (middle) | Q **95**, heals the first friend for **80** (45). E does not swap: a second press uses up the beacon and heals **110** within 3 m, herself too | **Echo**: 55 more after 30 ticks for those still there | **Far Song**: 4 m, and it removes slows | Go for Mira. She has no way out |
| **Mira: Guide** (right) | Beacon up to **8 m** away (5), lasts **180** (120). One friend within 5 m **of Mira** presses F and is there. She cannot swap. Q heals nobody | **Guard**: the friend arrives with a shield of 100 for 60 ticks | **Open Door**: a second friend may follow within 60 ticks | All see the beacon: stand on it with a stun ready |

Guide changes SPEC 38 in one point: the friend must stand near **Mira**, not near the beacon. Otherwise the jump hardly leads anywhere.

## What our simulation says

Throwaway code on a copy of the Kite branch (T-064, which contains Braum), with the new rank values (40 HP, 3%). The bots see most casts only
after 7 to 11 ticks. They block, step aside, chase and keep their distance, all with mistakes, at three skill levels. Open ground, no minions,
gates or walls. Every pairing is played from both sides with the same seeds. About 1.3 million fights in the last round.

### One against one at rank 1: wins in 100 of the row

3,000 fights a cell, give or take 2. *No tree* is the hero as he is today.

| | Asura | Iron Body | Hammer | Vanguard | Warden | Hunter | Longbow | Average |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| **Asura** | 50 | **57** | 42 | 75 | **91** | **37** | 84 | 62 |
| **Iron Body** | 43 | 50 | **59** | **91** | 77 | 19 | **89** | 61 |
| *Jinwoo, no tree* | 26 | 43 | 38 | 74 | 68 | 32 | 87 | 53 |
| **Hammer** | **58** | **41** | 50 | 70 | **58** | 0 | 60 | 48 |
| **Vanguard** | 25 | 9 | 30 | 50 | 26 | 1 | **77** | 31 |
| **Warden** | 9 | 23 | 42 | **74** | 50 | 0 | 46 | 35 |
| *Braum, no tree* | 37 | 31 | 50 | 61 | 68 | 1 | 65 | 45 |
| **Hunter** | **63** | **81** | **100** | **99** | **100** | 50 | 27 | 74 |
| **Longbow** | 16 | 11 | 40 | 23 | 54 | **73** | 50 | 38 |
| *Kite, no tree* | 57 | 78 | 100 | 99 | 100 | 53 | 32 | 74 |

### Three against three: wins in 100 of the team that has this tree

Jinwoo, Braum and Kite on both sides, every mix of trees.

| | Rank 1 | Low / middle / high skill | Rank 6 | Rank 3, with upgrade 1 / 2 |
|---|---:|---|---:|---|
| Iron Body | 53.1 | 52 / 53 / 54 | 52 | Mountain 52.5 / Reversal 53.3 |
| Asura | 46.9 | 48 / 47 / 46 | 48 | Lunge 46.8 / Unbroken 47.4 |
| Hammer | 50.4 | 50 / 50 / 51 | 51 | Breaker 51.0 / Counterblow 51.5 |
| Vanguard | 50.4 | 51 / 51 / 50 | 51 | Impact 50.7 / Rally 49.2 |
| Warden | 49.2 | 49 / 49 / 50 | 48 | Escort 47.5 / Anchor 50.1 |
| Hunter | 47.8 | 47 / 48 / 48 | 49 | Twin Arrow 47.2 / Tailwind 46.9 |
| Longbow | 52.2 | 53 / 52 / 52 | 51 | Nail 53.1 / Close Quarters 52.7 |

100,000 fights at rank 1, 200,000 at rank 3, 20,000 in each of the others. Give or take 1 at most.

### What we learned

1. **Alone and together are two different games.** Hunter averages 74 in duels and 48 in a team, Longbow 38 and 52, Warden 35 and 49. Judged only by duels, two good trees would have been thrown out.
2. **50 health can decide a match-up.** Asura fell from 75 to 52 wins against Vanguard when we gave him 1,000 HP instead of 1,050: one hit less to die. So health changes only with a new measurement.
3. **The spec's Asura gave without taking.** It cost 40 damage and still beat Jinwoo without a tree 62 to 38, because it is so much faster.
4. **Losing the stun costs Warden a lot.** Without the extra health and the caught blow his team won only 44 of 100. With both it is even.
5. **Some upgrades are clear answers.** Longbow with Close Quarters wins 26 against Asura, 32 against Iron Body and 64 against Hammer. With Nail it is 15, 8 and 29, but Nail is a little better against Hunter and in teams.

### What is not proven

- **Iron Body is ahead of Asura in teams**, by 5 to 9 points against every enemy tree except Warden, where they are equal. Asura has the duels against Jinwoo, Warden and Hunter, and faster
  camps, which the test does not count. If people see the same, turn one screw: Iron Body's health.
- **Some upgrades came out nearly equal against everyone:** Lunge and Unbroken, Mountain and Reversal, Twin Arrow and Tailwind. Our bots may not use them well enough to show a difference. Breaker
  beat Counterblow in most duels, and Impact did better than Rally nearly everywhere. Look there first.
- **Every Braum loses to a Kite who runs** (0 or 1 of 100), with or without trees. That is Braum against Kite on open ground, not a matter of trees. Lanes, gates, minions and Rampart are missing here. The matrix and T-071 have to look at it.
- Braum's Rampart does not exist. R71 and R72 were imitated. R69, R70 and R73 (T-065) were not in.
- Nobody played it. Whether a tree **feels** like another hero, only a player can say.

## What others do, and what went wrong

| Game | What they do | What happened | What we take |
|---|---|---|---|
| **Dota 2, facets** | From May 2024: choose one version of your hero before the match [1][2] | For most heroes one was clearly better, some were picked over 95 times in 100 [2]. All removed in March 2026 [1][3]. We found no reason in Valve's own words | Few trees, each for another job, and a pick rate we watch |
| **Heroes of the Storm, Varian** | One choice makes him a tank or one of two fighters. In 2016 the tank got 50% more health and attacked 25% slower, one fighter 75% more damage for 10% less health [4] | In 2022 a player cited 74 in 100 for the tank. Others blamed teams that lacked one [5] | The nearest model for give and take. The warning: if the team needs a tank, the choice is already made |
| **Heroes of the Storm, talents** | Made for each hero. The right one depends on map, enemies and own team. Everyone's picks are in Tab [6] | A talent that nearly everyone took was cut [7]. For another, moving it into the base hero was one idea [8] | If everybody takes it, it is no choice |
| **League, Kayn** | Becomes a bruiser or an assassin during the match, by whom he hits: melee or ranged [9] | In his first weeks the bruiser was the usual choice, and most dismissed the assassin [9] | The same pair as Jinwoo's. Our numbers lean the same way, so watch it |
| **League, mythic items** | One big item that shapes the build | Removed: by Riot's estimate only about half of the champions were well served [10] | Made for each hero, not one system for all |
| **Smite 2, aspects** | A god may give up a core part of the kit for another one: healing for health, or healing for damage [11] | - | The clearest give and take. Our Warden, Needle and Tempest work like that |
| **Predecessor, augments** | One of three for each hero, before the match. Some cost something: 85% less cooldown for 60% less damage [12] | - | Three can work, with the price in plain sight |
| **Overwatch 2, perks** | Two small choices in a match. The goal: none always right, none always wrong [13] | Perks that only strengthened what a hero did anyway, or felt passive, were replaced [13] | Rule 3 above |
| **Battlerite** | First one choice each round, then five before the match, later items between rounds [14][15] | Good combinations had to be planned rounds ahead, so there was less choice than it seemed [15] | Two moments, and no upgrade that needs a plan |
| **Lost Ark, Breaker** | Two ways to play one class: one with a big shield, in front of the boss, the other without it, free to strike from any side [16] | - | Jinwoo's compass: hard to move, or fast and exposed |
| **World of Warcraft** | Trees full of small percentages | Its designers called them beyond repair. With plain numbers there is nearly always one right answer [17][18] | No tree of percentages |
| **Deadlock** | Upgrades of an ability without a fork, says a player who proposed one [19] | Another player feared that all would copy the best path [19] | Nothing to borrow here |

**Borrowed:** bruiser or assassin from Kayn, health against damage from Varian, giving up a core part from Smite 2, picks in Tab from Heroes.
**Ours:** the chain that one block breaks, the hammer that a block makes ready, the blow caught for a friend, a mage who chooses between "wide and
unblockable" and "hard and blockable", and the secret tree with the open answer. Most of it hangs on the perfect block, the heart of our game.

## What T-043 must change

The rules in `Sim/Choices` know exactly two sides, and a pick works as soon as it is made.

| Today | Change |
|---|---|
| `ChoiceSide` is Left or Right, for trees and upgrades | Trees get a number of their own, 1 to 3. Upgrades keep Left and Right |
| `ChoiceNode.IsKnown` allows two trees for every hero | `Pick` is told how many trees this seat's hero has (2 or 3). A third one for Jinwoo is refused as `UnknownNode` |
| `Apply` works from the pick on | `Apply` gets the tick and does nothing before the deadline of that tier |
| Nothing says who may know a pick | The own team at once, the enemy from the deadline on. The snapshot filter must hide it |
| Default is the left one | Stays |

Tests that change: `First_pick_is_final` and `Waits_for_the_cast` (takes effect at the deadline), and the unknown nodes. New: three trees, a third one on a hero with
two, secrecy. The times, `CooldownCarry` and the checksum order stay. SPEC 37 then counts **48** versions (6 heroes + 14 trees + 28 upgrades), not 42.

## Tickets that follow

| | Ticket | Owns | Proof |
|---|---|---|---|
| A | **Three trees and a secret pick.** The table above | `Sim/Choices/**`, its tests | the new cases above |
| B | **A pick changes the hero.** An order for the pick, `HeroState.Def` may change (today it is fixed for the match), share of HP, cooldowns, replay, snapshot | `Sim/World/HeroState.cs`, `Sim/Loop/**`, protocol | a pick while dead, in a cast, after a reconnect. The enemy's snapshot shows nothing before 02:15 |
| C | **Jinwoo's trees.** New settings: chain, layers, reach of the cross | `Sim/Heroes/Jinwoo/**`, `Sim/Casting/**`, `Sim/Combat/**` | a chain for each hero, a block breaks it, a shield does not, layers fall on tick 120 |
| D | **Braum's trees.** A block makes Q ready, leap to a friend, caught blow, longer charge | `Sim/Heroes/Braum/**`, `Sim/Casting/**`, `Sim/Combat/**` | the friend dies or walks away during the leap, both teams mirrored |
| E | **Kite's trees.** Weak up close, arrows give time back, arrow ready after a leap, second arrow | `Sim/Heroes/Kite/**`, `Sim/Projectiles/**`, `Sim/Combat/**` | the edge at 3.5 m, two arrows on one guard |
| F | **The choice on the screen.** Cards with gives and costs, keys 1 to 3, Tab, looks on the body | client, Unity (PC) | Michael plays it |
| G | **The matrix with trees**, and these fights as a command of our own | `Tools/Relay.Tools/**` | every flag has a verdict, the tables above are played again |
| H | **Sable, Vex, Mira**: each kit first, then the trees, one ticket for each hero | one hero each | measured as above before the numbers are fixed |
| I | **Measure with whole matches** (T-066 bots, then people) | report | see below |

A, then B. Then C, D and E one after another, because all touch `Sim/Combat`. D after T-065, E after T-064. F after B. G after C to E.

**When is a tree right?** (Our own targets.) With two trees each is picked 30 to 70 times in 100, with three 20 to 50. No tree wins more than 55 in 100 over all. Outside of that, change the price
first and the gift second. If nearly everyone takes it, move it into the base hero and make a new tree.

Rulings to add: this page replaces the trees in SPEC 13, 14, 15 and 37 and their lines in 38. The secret pick replaces "apply before the next new cast" in SPEC 15 and narrows R8 and R29 (both only from the deadline
on). Iron Body replaces "two offensive paths" in SPEC 12 (R65).

## Sources

Read on 22 December 2026. "Told by" means a news site, wiki or player, not the makers.

1. Told by Hotspawn, 25 Mar 2026: https://www.hotspawn.com/dota2/news/new-dota-patch-7-41
2. Told by a private blog with pick rates, 2026: https://bnidevs.github.io/blog/dota_facets.html
3. Told by PCGamesN, March 2026. It says they lasted ten months, which does not fit the dates in [2]: https://www.pcgamesn.com/dota-2/7-41-patch-notes
4. Blizzard, patch notes, 15 Nov 2016: https://news.blizzard.com/en-us/article/20372990/heroes-of-the-storm-patch-notes-november-15-2016
5. Players in Blizzard's forum, April 2022: https://us.forums.blizzard.com/en/heroes/t/varians-taunt-and-coloss-arent-seen-that-often/57172
6. Blizzard, designing the talent system, undated: https://news.blizzard.com/en-us/article/14665104/from-the-bullpen-designing-the-talent-system
7. Blizzard, balancing, undated: https://news.blizzard.com/en-us/heroes-of-the-storm/17989308/null
8. Told by Icy Veins, undated: https://www.icy-veins.com/forums/topic/15894-hots-developers-to-foster-talent-diversity/
9. ESPN, 4 Aug 2017: https://www.espn.com/gaming/story/_/id/20248983/the-many-faces-many-uses-kayn
10. Riot, 14 Sep 2023: https://www.leagueoflegends.com/en-us/news/dev/quick-gameplay-thoughts-addressing-mythics/
11. Told by Dot Esports, 24 Jan 2025: https://dotesports.com/smite/news/all-aspects-and-how-they-work-in-smite-2
12. Omeda, patch 1.6, 4 Jun 2025: https://predecessorgame.com/news/patch-notes/v1-6-patch-notes
13. Blizzard, before season 16, 2025: https://news.blizzard.com/en-us/article/24187726/directors-take-season-16-on-the-horizon
14. Stunlock, patch 0.14, 20 Oct 2017: https://blog.stunlock.com/patch-0-14/
15. Stunlock, 6 Feb 2019: https://blog.stunlock.com/the-big-patch/
16. Lost Ark, 13 Mar 2024: https://playlostark.com/en-gb/news/articles/breaker-breakdown
17. Told by PC Gamer, 9 Dec 2011: https://www.pcgamer.com/blizzard-tackle-world-of-warcraft-talent-revamp-criticisms-say-old-model-is-unfixable
18. Told by Engadget, 8 Dec 2011: https://www.engadget.com/2011-12-08-ghostcrawler-on-seeing-the-forest-for-the-talent-trees.html
19. A proposal in Deadlock's forum, undated: https://forums.playdeadlock.com/threads/branching-hero-ability-upgrades-potential-concepts-and-core-idea.57746
