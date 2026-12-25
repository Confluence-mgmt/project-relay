# Stats

The stat system of Project Relay (T-095, 23 December 2026). It replaces "no armour, no crit, no items" in `SPEC.md` 05, the ranks of `SPEC.md` 08 and R81, and
the base numbers of 11. Items are in `ITEMS.md`, the two specs of each hero in `TREES.md`.

## For Michael: two minutes

You were right: we had no stat system. A hero had health, damage and speed, and gold turned into "ranks" by itself. Now we have League's system, made smaller.

**A stat sheet that a League player knows.** This is everyone at level 1, and what each level adds:

| | Health | Armor | Magic resist | Attack damage | Attacks a second | Range | Move speed |
|---|---:|---:|---:|---:|---:|---:|---:|
| **Jinwoo** | 880 (+38) | 25 (+1.5) | 30 (+1) | 100 (+3) | 1.00 (+1.5%) | 2.0 m | 5.5 |
| **Braum** | 1,100 (+45) | 35 (+2) | 32 (+1.25) | 92 (+2.5) | 0.91 (+1.2%) | 2.2 m | 5.0 |
| **Kite** | 830 (+33) | 18 (+1.25) | 26 (+1) | 76 (+2.5) | 1.15 (+2%) | 7.0 m | 5.4 |
| **Sable** | 865 (+34) | 18 (+1.25) | 28 (+1) | 68 (+2) | 0.95 (+1%) | 6.0 m | 5.1 |
| **Vex** | 940 (+36) | 23 (+1.5) | 30 (+1) | 86 (+3) | 1.11 (+1.5%) | 1.9 m | 5.8 |
| **Mira** | 900 (+36) | 20 (+1.25) | 30 (+1) | 72 (+2) | 1.05 (+1%) | 5.5 m | 5.2 |

**How it works, in five lines:**
1. **Armor** cuts physical damage, **magic resist** cuts magic damage. Each point is worth 1% more health against that kind. 25 armor: you take 80%. 100 armor: you take half.
2. **Gold buys items, items give stats.** Gold no longer turns into power by itself.
3. **Levels come from XP**, as in League: be near a minion when it dies. Ten levels, because our match is half as long. You reach 3 at about 2:00 to 2:30 and 6 at about 6:00. The tenth is a reward: with items six of ten players get it, at about 11:40.
4. **Your ultimate comes at level 3** and gets stronger at 6 and 9.
5. **Every hero is physical or magic with every button**, so you can read the other team and buy the right defence.

**What we left out:** mana, and everything that is only there to be a number on a sheet. **Critical hits** are luck, as in League (R123): crit chance on items, 200% damage, and
nobody knows before the hit lands. As in League it is not pure luck: after misses the chance rises, after a crit it falls.

**What it costs.** Gold that buys power makes a lead worth more. How much, and what holds it back, is measured in `ITEMS.md`.

---

## Every stat of League: take, make smaller, or leave out

| Stat | Ours | Why |
|---|---|---|
| Health, armor, magic resist | **Take**, same formula | One rule for the whole of defence, and a League player knows it |
| Attack damage (AD) | **Take** | Basics do 100% of it. Physical abilities add a share of the AD from items |
| Ability power (AP) | **Take** | Sable and Mira. One common "power" would be shorter, but then every damage item fits every hero, and the shop has no roles |
| Attack speed | **Take**, same cap: 2.5 a second | |
| Ability haste | **Take** in place of cooldown reduction | Each point is worth the same as the one before. That is why Riot made the change [1] |
| Critical strike | **Take** | Luck, smoothed as in League. See below |
| Lifesteal | **Take** | Basics only |
| Omnivamp | **Leave out** | A second stat for healing from damage. If a spec heals from an ability, its text says so |
| Lethality, armor penetration, magic penetration | **Take** three: flat armor, % armor, % magic resist | The answers to a tank. Armor *reduction* (the target loses armor for all) is left out |
| Move speed | **Take**, only on boots and in passives | |
| Tenacity | **Take**, on one pair of boots | Our stuns last half a second. More of it would delete Braum |
| Heal and shield power | **Take**, on one item | For Mira and later supports |
| Healing cut ("grievous wounds") | **Take**: 40%, as League does now [2] | One item each for basics, magic and tanks |
| Health regeneration | **Small**: 1 a second for all, never on items as a stat | Without mana, regeneration is the only thing that would let you stay in lane for ever. Camps must hurt (R82) |
| Mana, energy | **Leave out** | Cooldowns already say when you may press a button |
| Adaptive force | **Leave out** | It exists so that one rune fits both kinds of damage. We have no runes |
| Critical damage, slow resist, physical vamp, spell vamp, gold generation | **Leave out** as stats | Too rare to be read on a sheet. Crits do 200%, as in League [3]; one item changes that |

That is 15 numbers on a hero, of which most players watch six.

**Why not Dota's way.** There one attribute feeds several stats at once: a point of agility is armor and attack speed, and for some heroes damage too [4]. That is rich, but you cannot say in one
line what an item does for you. League's items say it. You said it yourself.

## The formulas

Whole numbers only. Shares in basis points (bp), 10,000 is 100%. Every division names its rounding.

| What | Rule | Rounding |
|---|---|---|
| Damage before defence | base of the level + share x (AD from items, stacks and specs, or AP). A basic: all of the AD | down, once |
| Crit | x 2 | none |
| Armor that counts | armor x (10,000 - armor penetration bp) / 10,000, then minus lethality, never below 0. This is League's order [5] | down |
| **Damage** | before defence x attacker bp x target bp x 100 / (10,000 x 10,000 x (100 + armor that counts)) | **to the nearest whole number**, a half goes up, at least 1. One division, once for each hit |
| Magic damage | the same with magic resist and magic penetration | the same |
| True damage | no armor, no magic resist. Only the fountain and the Smith | |
| Cooldown | base x 100 / (100 + haste), fixed when the button is pressed. New haste changes the next cooldown, not a running one | up to a whole tick |
| Time between basics | base ticks x 10,000 / (10,000 + attack speed bp), counted in **hundredths of a tick**. The hundredths are carried on while he attacks without a pause, and forgotten when he pauses. At least 12 ticks | down to a hundredth |
| Windup of a basic | the same share, at least 3 ticks | **to the nearest tick**. Down would give Kite 5 ticks instead of 6 for the 2% of level 2 |
| Lifesteal | share of what the target really lost | down |
| Healing under a healing cut | x 60 / 100 | down |
| Several shares on one stat (spec +20%, item +5%) | added first, then used once: +25% | down |
| Stun, root, taunt with tenacity | ticks x (10,000 - tenacity bp) / 10,000 | down |
| Growth | first value + (level - 1) x growth. Quarters and halves are kept as hundredths until the end | down |

- **Why the nearest and not down:** with armor the hits are smaller, and one of Jinwoo's jabs is 40.7. Rounding down took 2% from him and nothing from someone with big hits.
- **Why hundredths of a tick:** Kite shoots every 26 ticks. 3% attack speed would be less than a tick, and buy nothing. Carried on, every point counts. It is the trick of R9.
- **League's growth is a curve** that pays more at later levels [6]. Ours is a straight line: ten levels in twelve minutes are too few to feel the bend.
- What stands **outside** of the damage rule stays as it is: a perfect block takes everything and comes first. What it absorbed is counted **before** armor and magic resist (R117), so buying
  defence never makes a good block pay less. Shields take damage after armor. The execute
  of Dragon Kick looks at the share of health.

### Crits (R123)

Each basic that is released at somebody who can feel it is a throw of the dice with the crit chance of the sheet. A crit does 200%, with Dead Eye 230%.

- **Not pure luck, as in League** [3]: the chance of the next basic is the one of the sheet plus a fifth of the luck he is owed. What he is owed grows by his chance with each basic and falls by a whole crit with each crit.
  Never more than twice the chance of the sheet, which five misses in a row reach. With 25%: 25, 30, 35, 40, 45, 50, 50 ... and 10 after a first lucky one. In the long run it is exactly what the sheet says.
- **After very long bad luck** a crit does not bring the chance down at once, because he is still owed more. After 16 misses at 25% it stayed at 50% for at least 14 more hits, with four crits among them. League looks back at five
  misses at most [3]. We do not: we tried that cap, and in the long run 25% became 24.4% and 10% became 8.7%. The sheet must not lie, so the debt stays. It is rare: about one wait in 3,000 is that long.
- What that does with 25%: two crits in a row are rarer than with plain dice, and waiting more than ten hits happens in less than 3 of 100 cases instead of 6 (`CritTests`).
- **Server only.** The dice come from the match's seed, the hero and the number of his basic. So a replay has the same crits, and what others do changes nothing. The seed never leaves the server. The client never predicts a crit: it shows one when it lands.
- **Blocks:** a crit is blocked like any basic, and then it is spent.
- **Abilities do not crit,** unless a card says so. One does: the last punch of Killing Blow, always, for 150%. So luck never decides whether a button kills, and "one button never kills a healthy hero" holds as before.
- Gates, cores and ramparts are never hit by a crit, as in League [3].

## The heroes

**Where the numbers come from.** Every hero gave up health for the armor he now has, so that he is as hard to kill as before: Kite had 980 health and has 830 with 18 armor (979 against physical hits). AD, range and
speed are the old ones. Jinwoo is the exception, see below.

| Level 1, no items, wins in 100 | Jinwoo beats Braum | Jinwoo beats Kite | Braum beats Kite | 3v3: Jinwoo / Braum / Kite |
|---|---:|---:|---:|---|
| Rules 1.29, before the new block | 54 | 78 | 22 | 45 / 49 / 56 |
| With T-092: block of 2.5 s, dragon after 0.4 s | 78 | **97** | 22 | 56 / 45 / 50 |
| **With stats and Jinwoo's new numbers** | 47 | 84 | 25 | 48 / 49 / 53 |
| **The same in the game itself, relay-1.42** (T-110) | 49 | 88 | 23 | 48 / 47 / 55 |

4,500 duels for each number and 12,000 or more team fights, give or take 2.

**What Jinwoo pays for the block and the quick dragon (R116):** 1,200 health would be 980 with 25 armor. He gets **880**, and Dragon Kick does **200** instead of 300. That brings the duels and the teams back to where they
were. He keeps the punches, the block and the 0.4 seconds as Michael wants them.

**Can he kill Kite from full health from afar? No.** The dragon alone takes about a fifth of her at level 3 and finishes only below 15%. The rest of his damage needs four fists in a row at arm's length, for over a second. She can
block one of them (her W), leave the cone (her E), or be out of reach. That is the answer, and it holds with items: **the
fists alone never kill a healthy hero of his level**, not even all five of Killing Blow with his whole build. All five **and** the dragon can (`TREES.md`).

**One warning for whoever tunes this:** 10 health decided a match-up. In an earlier round Jinwoo won 45 of 100 against Braum with 980 health and 65 with 990, because Braum then needed one more hit. Never change health without
measuring again.

**The rhythm of the basics, exact.** The sheet at the top is rounded. The rules use these:

| | Jinwoo | Braum | Kite | Sable | Vex | Mira |
|---|---:|---:|---:|---:|---:|---:|
| Time between basics, in hundredths of a tick | 3,000 | 3,300 | 2,600 | 3,150 | 2,700 | 2,850 |
| Attacks a second | 1.00 | 0.91 | 1.15 | 0.95 | 1.11 | 1.05 |
| Windup in ticks | 6 | 9 | 6 | 7 | 6 | 6 |

**Levels make fights neither shorter nor longer.** From level 1 to 10 a hero gains about 36% health and 11 to 18 armor, together about 50% harder to kill, and 45 to 50% more from
basics.

### Physical or magic, and what each button gains from items

Base damage of every ability grows by **4% of its first value a level**. The ultimate gains another 12% of its first value at level 6, and 25% (in place of the 12) at level 9. The shares of AD, AP and health do not grow.
Example, Dragon Kick at level 9: 200 + 200 x (8 x 4% + 25%) = 314, plus 120% of the AD.

| Hero | Basic | Q | W | E | R |
|---|---|---|---|---|---|
| **Jinwoo** | physical | physical. Each jab 55 **+25% AD**, the cross 200 **+90% AD** | - | - | **magic**: the dragon is fire. 200 **+120% AD** |
| **Braum** | physical | physical. 155 **+70% AD** | - | **magic**. 100 **+8% of his health from items** | **magic**. 170 **+8% of his health from items** |
| **Kite** | physical | physical. 145 **+80% AD**, later targets 95 **+50% AD** | - | - | physical. 310 **+120% AD** |
| **Sable** | physical | magic. 165 **+70% AP** | shield 90 **+40% AP** | no damage | magic. 260 **+100% AP** |
| **Vex** | physical | physical. 2 x 90 **+45% AD** each | - | physical. 100 **+60% AD** | magic. 260 **+110% AD** |
| **Mira** | physical | magic. 140 **+60% AP**. Heal 45 **+25% AP** | heal 70 **+30% AP** | - | magic. 75 **+25% AP** a second. Heal 45 **+15% AP** |

"AD" here means the AD that does not come from the level: items, stacks and specs. Each ability has one share and no more, so a card stays one line.

**The first three heroes are mostly physical**, by our estimate about three quarters of their damage. Until Sable is in the game, magic resist is worth little, and we say so on the card of those items. That
is the reason why Braum's charge and Jinwoo's dragon are magic: otherwise armor would be the only right answer.

## Levels: XP, as in League

Gold is spent now, so it cannot also be the level. The ranks of R81 go, and with them "3% damage and 40 health for gold".

| Level | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| XP for this one | 60 | 80 | 100 | 120 | 140 | 160 | 180 | 200 | 220 |
| All together | 60 | 140 | 240 | 360 | 500 | 660 | 840 | 1,040 | 1,260 |
| **Reached at, in our bot matches** | 0:50 | **1:40** | 2:45 | 4:00 | **5:25** | 7:00 | 8:45 | **10:25** | 11:40 |
| By how many heroes | all | all | all | all | all | all | 98% | 86% | **59%** |

| Source | XP | Who |
|---|---:|---|
| Melee minion / archer / ram | 12 / 8 / 24 | Every living enemy hero within **12 m**, seen or not (R118), and whoever has the last hit, however far away (R119). Alone: all of it. Two get 65% each, three 43% each. League's shares [7] |
| Camp | 48 | Who kills it |
| Hero | 30 + 10 for each of his levels | Everyone with a part in it or within 12 m, the same shares. For each level more than one that he is above you 20% more, below you 20% less, between 40 and 200%. League does it so too [7] |
| Gates, Smith | 0 | They pay in gold and rams |

- A wave is 52 XP. **You get XP without the last hit**, so a beginner who misses falls behind in items, not in levels. That is the softer half of a lead.
- **Death costs XP** without a rule for it: the waves you miss.
- The times are of those who get there, and from the bench **with items**. The others are still a level behind when the match ends. Without items everybody is half a minute to a minute later, see "Alive since T-110".
- **No skill points.** In League a level is also a choice of which button grows. We leave it out: two choices in a match, the spec at 2:00 and the upgrade at 6:00, are the ones that matter, and all
  buttons grow together.
- **The ultimate:** level 3 instead of the clock at 1:30. It comes at about the same time, but now a player who was driven out of lane gets it later. League's level 6 moment, earlier, because our
  match is shorter.
- **When max health changes**, by a level, an item or a spec: less maximum only cuts off what is above it. More maximum gives the same amount of health, **but only for what is above the highest maximum of this life**. So a new item or
  level heals by its health, and going down and up again gives nothing, however often. A return to life starts with full health and a new highest. A dead hero levels and shops too and stays dead.
- XP is seen by its owner. The level is seen by all who see the hero, and in Tab as it was last seen.

## Minions, camps, gates and the Smith

Heroes grow, so the world must grow, or a carry would one-shot a wave at 8:00.

| | At 0:00 | Grows | Kind of damage |
|---|---|---|---|
| Minions and rams | as today | health and damage **+4% of the first value each full minute** | physical |
| Fang, Shell | as today (R82) | the same, **+5%** health, +4% damage | physical |
| Ember | as today | the same | **magic**: its bolt is fire. Magic resist has a use in the jungle from the first day |
| Gate, core | as today | shots **+4%**. **Armor 0, and 12 more each full minute, as soon as there are items** (until then 0, see "Alive since T-110"). At 10:00 it takes 45% of a hit | physical |
| The Smith's strike | **15% of max health**, true (180 today is 15% of Jinwoo) | with the heroes | true |
| His return, Forged Guard | 12% of max health, as today | with the heroes | true |
| Fountain | as today | - | true |

- **Unit against unit nothing changes:** only the hits of heroes meet the extra health, so waves push as they were measured (T-051).
- **The armor of the gates is the screw for the length of a match.** On an earlier version, strong bots with 8 a minute were done at 11:33, and the team ahead at 8:00 won 77%. With 12 it was 12:02 and 68%, with 16 12:26 and 69%.
- **Why gates get armor and not more health:** the marks at 75, 50 and 25% (R80) stay at 1,800, 1,200 and 600.
- **Items make you quicker in the jungle.** Until now R81 forbade that a lead helps there. With items it cannot be avoided. The growth of 5% keeps a camp at about the same length for a hero who buys at the usual pace.
- Camps now meet Jinwoo with 880 health and 25 armor in place of 1,200 health: their hits hurt him about 11% more than before, the others as before. With his new block he can afford it.

## What changes in the papers

| Replaces | With |
|---|---|
| SPEC 05 "no crit, mana, armor, lifesteal", "damage = floor(...)" | The formulas above. Mana and random evasion stay out |
| SPEC 08 "no XP or level curve", R25 (the rank against gates), R81 second half (ranks) | Levels. The death time of R81 stays |
| SPEC 08 "R unlocks at 01:30" | Level 3 |
| SPEC 10, R84: strike of 180 | 15% of max health |
| SPEC 11: health of the six. SPEC 12: Dragon Kick 300 | The tables above |
| R82: "a lead must never speed up the jungle" in PACE.md | See above |
| PACE.md, bounty: "we only have gold" | Still true. The bounty counts gold **earned**, never gold in the pocket |

## What is measured and what is thought through

- **Measured:** level 1 of Jinwoo, Braum and Kite against today's rules, the times of the levels, everything about items and specs in the other two documents. All with bots. The bench is throwaway code on
  a copy of T-092, the block and the kick included.
- **Vex is measured** since T-137, see the end of "Alive since T-110". **Only thought through:** Sable. The Smith. Ember's magic (it was physical in the test).
- **Mira** is measured in the game itself, see the end.
- **The bots are not people.** T-092 taught them to hold the block and to walk around one, but nobody has played against it with stats. The ticket "Balance again" in `ITEMS.md` repeats all of it.

## Alive since T-110

Armor, magic resist, levels and growing units are in the match (relay-1.42, protocol 12). Items and specs are not, and attack speed, haste and move speed came from the kit until T-112.
Before is relay-1.41 with everything else that was open then. 4,500 duels or 24,000 team fights a number, ±2, and 300 matches a column.

| | Before | Level 1 | Level 3 | Level 6 | Level 10 |
|---|---:|---:|---:|---:|---:|
| Jinwoo beats Braum | 75 | **49** | 58 | 55 | 55 |
| Jinwoo beats Kite | 97 | **88** | 94 | 95 | 96 |
| Braum beats Kite | 25 | **23** | 28 | 31 | 40 |
| 3v3: Jinwoo / Braum / Kite | 55 / 44 / 51 | **48 / 47 / 55** | 49 / 48 / 54 | 50 / 47 / 53 | 51 / 47 / 53 |

| First three camps | Before | Now |
|---|---:|---:|
| Jinwoo | 143 s, 64% health left | 138 s, 63% |
| Braum | 141 s, 66% | 138 s, 63% |
| Kite | 185 s, 68% | 186 s, 65% |

| Whole matches | Regular bots, before | now | Strong bots, before | now |
|---|---:|---:|---:|---:|
| Half are over at | 13:40 | 13:59 | 13:15 | 13:17 |
| Reach 15:00 | 30% | **38%** | 28% | 26% |
| Ahead in gold at 8:00 wins | 49% | 50% | 56% | 53% |
| Ahead in gold at 10:00 wins | 57% | 59% | 60% | 59% |
| Takedowns a match | 13.0 | 11.2 | 11.1 | 9.5 |

These are the bots of before T-097. The new ones stay out of a gate's reach and end fewer matches, before the stats too: with relay-1.37 70% of the regular and 40% of the strong matches reach 15:00,
with relay-1.42 76% and 50%. Items are what shall end them, so nothing was tuned for that here.

**Levels by the minute, regular bots, on average:**

| | 2:00 | 3:00 | 4:00 | 6:00 | 8:00 | 10:00 | 12:00 | 14:00 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Solo | 2.5 | 3.5 | 4.2 | 5.6 | 6.7 | 7.7 | 8.7 | 9.5 |
| Jungle | 2.5 | 3.3 | 4.1 | 5.3 | 6.4 | 7.4 | 8.3 | 9.1 |
| Carry | 3.1 | 4.0 | 4.8 | 6.2 | 7.4 | 8.4 | 9.4 | 9.9 |

So the carry has the ultimate just before 2:00 and the other two at about 2:30, a minute later than the clock of 1:30 gave it.

**What to know**
- **The gates had no armor then.** Since T-131 it is 3 a minute (ITEMS.md, "Everything alive"). With 12 a minute and nothing to buy, 79 of 100 matches ran into the clock. With 3 half of them lasted 14:52. With items in the shop (T-123) it is still 97 of
  100 with 12, and with 0 half of them end before the clock (ITEMS.md, "Buying in a match").
- **Gold buys items since T-123.** Before that a lead in gold was only a number.
- **From level 3 on Jinwoo beats Kite 94 to 96 times in 100, one against one**, against 97 before. In teams she is ahead of him. Whoever balances again should look at this first.
- **A lead of a level is no lead in the match:** ahead at 8:00 wins 45% (regular) and 53% (strong).
- **The Smith's strike pays less for a block:** 15% of 880 is 132, one step of Jinwoo's bonus where 180 were two. From level 5 on (155) it is two again.
- **Health comes back, 1 a second,** for all who live, also in a fight. That is new.
- In a duel without a map nobody earns experience, so the real kit has no ultimate there. The practice kit has it at once, as before.
- The matrix (`MATRIX.md`) found nothing new. The bots on a bad line stay inside the limits of `PING.md`, thanks to T-116: without it Jinwoo had 1.57 errors a minute at 80 ms, because he lives long enough to dash more.

**Vex joins (T-137, relay-1.46).** With 880 health as thought through he won 41 of 100 fights of three against three. Now he has 940, acts again on the very tick after Lunge, and is free as soon
as Afterimage strikes. The same bench as above, with Vex in it: 3,000 duels, 24,000 team fights a number, ±2.

| | Level 1 | Level 3 | Level 6 | Level 10 |
|---|---:|---:|---:|---:|
| Vex beats Jinwoo | 54 | 59 | 48 | 50 |
| Vex beats Braum | 62 | 50 | 66 | 71 |
| Vex beats Kite | 89 | 89 | 94 | 93 |
| 3v3: Jinwoo / Braum / Kite / **Vex** | 52 / 47 / 56 / **46** | 53 / 47 / 54 / **46** | 54 / 47 / 54 / **45** | 55 / 47 / 53 / **45** |

- In the jungle he takes his first three camps by 127 s with 63% health left, Jinwoo by 132 s with 66%.
- In whole matches a team with Vex in the jungle beat the same team with Jinwoo in 52 of 100 (regular bots) and 45 of 100 (strong bots), 200 matches each, ±7.
- Kite alone against him has little chance, as against Jinwoo. In teams she is ahead of him. That is for the ticket that balances again.

## Pace alive since T-112

Attack speed, haste and move speed come from the sheet, levels and items together (relay-1.47). The bots, the matrix, the duel tools and the client's own prediction read the same sheet.

- **Attack speed counts in hundredths of a tick.** Whoever strikes the moment he can keeps what is left over for the next one. After a pause it starts again at nothing. So the 1.5% of a level are felt, and a hundred basics take what the sheet says.
- **The windup shrinks with it** and is fixed when it starts. The time to the next basic is worked out when the hit or the arrow leaves, with the attack speed of that moment.
- **Haste is for the next cooldown.** One that runs keeps its time, so buying haste never brings a button back at once. Of two charges each counts for itself.
- **Move speed** counts at once. Slows, bonuses and casts take their share of it.
- **The client** draws every basic on the server's tick, on lines of 30, 140 and 700 ms, and is never corrected for it (`PredictionTests`).

Without items, 4,500 duels or 24,000 team fights a number, give or take 2:

| | Level 1 | Level 3 | Level 6 | Level 10 |
|---|---:|---:|---:|---:|
| Jinwoo beats Braum | 49 | 58 | 48 | 54 |
| Jinwoo beats Kite | 88 | 93 | 93 | 93 |
| Braum beats Kite | 23 | 27 | 19 | 25 |
| 3v3: Jinwoo / Braum / Kite | 48 / 47 / 55 | 48 / 48 / 54 | 48 / 47 / 56 | 48 / 47 / 55 |

The first three camps: Jinwoo 124 s with 68% health left, Vex 125 s and 62%, Braum 128 s and 57%, Kite 176 s and 66%.

**Whole matches with items,** 300 each, no armor on the gates as it was then, and what 6 a minute would do:

| | Regular bots | Strong bots | Regular, armor 6 | Strong, armor 6 |
|---|---:|---:|---:|---:|
| End by the core | **75%** | **87%** | 49% | 79% |
| Half are over at | 13:18 | 11:56 | 15:00 | 13:16 |
| Ahead in gold at 8:00 wins | 55% | 58% | 61% | 58% |
| Ahead in gold at 10:00 wins | 58% | 59% | 62% | 61% |
| Half have the first, second, third full item by | 5:06, 10:12, 12:43 | 4:57, 10:01, 12:25 | 5:06, 10:25, 13:02 | 4:58, 10:20, 12:47 |

- **Most matches end by the core now,** as in League. So the armor of the gates stayed 0 then. Strong bots are a little too fast for `PACE.md` (12:30 to 14:00), and crits, passives and specs will make them faster: then 6 is the number to try.
- **Attack speed does not bring Kite back against Jinwoo.** One number that helps is his health per level, 30 in place of 38: he then beats her 85 to 87 times from level 6 on in place of 93, and in teams he falls from 48 to 45.
  We did not change it. Items and specs are not all alive, and all kits are looked at again later.
- The matrix found nothing new.

**Since T-131** penetration, crits, lifesteal, healing and tenacity count too, and gates get 3 armor a minute (ITEMS.md, "Everything alive").

## Sources

Read on 23 December 2026, on the League wiki if nothing else is said. Formulas are facts, the numbers for our heroes are our own.

1. https://wiki.leagueoflegends.com/en-us/Ability_haste
2. https://wiki.leagueoflegends.com/en-us/Grievous_Wounds
3. https://wiki.leagueoflegends.com/en-us/Critical_strike
4. Liquipedia, Dota attributes: https://liquipedia.net/dota2/Attributes
5. https://wiki.leagueoflegends.com/en-us/Armor_penetration and https://wiki.leagueoflegends.com/en-us/Armor
6. https://wiki.leagueoflegends.com/en-us/Champion_statistic
7. https://wiki.leagueoflegends.com/en-us/Experience_(champion)

## Mira, measured (T-138)

Her kit is that of `SPEC.md` 13, 15 and 38. Every damage and heal of her buttons is as it was thought. Two numbers of her body were too high: **900 health (was 950) and 72 attack damage (was 79)**.
4,500 duels or 24,000 team fights a number, ±2, on open ground with the bench of T-110. In the team fights each seat gets one of the four heroes by chance.

| | As thought, level 1 | Now, level 1 | Level 3 | Level 6 |
|---|---:|---:|---:|---:|
| Jinwoo beats Mira | 67 | **84** | 89 | 89 |
| Braum beats Mira | 32 | **56** | 60 | 56 |
| Kite beats Mira | 53 | **66** | 67 | 68 |
| 3v3, a seat with Jinwoo / Braum / Kite / Mira wins | 42 / 44 / 53 / 61 | **44 / 45 / 55 / 56** | 45 / 45 / 54 / 55 | 46 / 45 / 54 / 55 |
| Jinwoo, Braum and Mira beat Jinwoo, Braum and Kite | 72 | **65** | 62 | 65 |

- **Whole matches say the opposite:** in the lower lane in Kite's place her team wins 45 of 100 (regular bots) and 40 (strong), 150 matches each, ±8. On open ground everybody stands together, where her field and her bolt
  reach all, and in a match she stands alone in a lane for half of the time. Both are inside 40 to 60 for a seat. So nothing more was tuned.
- **She is a friend, not a duellist.** Alone she loses to all three. That is meant: health and damage went down, the heals did not.
- **No fight without an end because of heals.** Of 40,000 duels and team fights with one, two or six of her, none was undecided after 90 seconds. Three against three of her last 16 seconds, the usual three 19.
  Matches with her on both sides are as long as with Kite: the core falls in 20 and 26 of 100.
- **In the jungle** she clears the first three camps in 97 s and keeps 63% of her health when she keeps moving, Kite in 87 s with 62%. Whoever stands still dies, as with Kite.
- The matrix has her five causes, all of them like Kite's. It knows no second press of a button, so the jump to the beacon is only in `MiraTests`.
