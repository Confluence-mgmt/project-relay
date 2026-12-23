# Stats

The stat system of Project Relay (T-095, 23 December 2026). It replaces "no armour, no crit, no items" in `SPEC.md` 05, the ranks of `SPEC.md` 08 and R81, and
the base numbers of 11. Items are in `ITEMS.md`, the two specs of each hero in `TREES.md`.

## For Michael: two minutes

You were right: we had no stat system. A hero had health, damage and speed, and gold turned into "ranks" by itself. Now we have League's system, made smaller.

**A stat sheet that a League player knows.** This is everyone at level 1, and what each level adds:

| | Health | Armor | Magic resist | Attack damage | Attacks a second | Range | Move speed |
|---|---:|---:|---:|---:|---:|---:|---:|
| **Jinwoo** | 980 (+38) | 25 (+1.5) | 30 (+1) | 100 (+3) | 1.00 (+1.5%) | 2.0 m | 5.5 |
| **Braum** | 1,100 (+45) | 35 (+2) | 32 (+1.25) | 92 (+2.5) | 0.91 (+1.2%) | 2.2 m | 5.0 |
| **Kite** | 830 (+33) | 18 (+1.25) | 26 (+1) | 76 (+2.5) | 1.15 (+2%) | 7.0 m | 5.4 |
| **Sable** | 865 (+34) | 18 (+1.25) | 28 (+1) | 68 (+2) | 0.95 (+1%) | 6.0 m | 5.1 |
| **Vex** | 880 (+36) | 23 (+1.5) | 30 (+1) | 86 (+3) | 1.11 (+1.5%) | 1.9 m | 5.8 |
| **Mira** | 950 (+36) | 20 (+1.25) | 30 (+1) | 79 (+2) | 1.05 (+1%) | 5.5 m | 5.2 |

**How it works, in five lines:**
1. **Armor** cuts physical damage, **magic resist** cuts magic damage. Each point is worth 1% more health against that kind. 25 armor: you take 80%. 100 armor: you take half.
2. **Gold buys items, items give stats.** Gold no longer turns into power by itself.
3. **Levels come from XP**, as in League: be near a minion when it dies. Ten levels, because our match is half as long. You reach 3 at about 1:40, 6 at about 5:30, 10 at about 11:30.
4. **Your ultimate comes at level 3** and gets stronger at 6 and 9.
5. **Every hero is physical or magic with every button**, so you can read the other team and buy the right defence.

**What we left out:** mana, and everything that is only there to be a number on a sheet. **What is ours:** a critical hit is not a roll of the dice. It fills up. With 25% crit, every
fourth hit is a crit, and both players see it glowing before it comes. So you can block it. Luck does not decide a duel in a game about blocking.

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
| Critical strike | **Take, without luck** | Chance fills a meter. See below |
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

That is 13 numbers on a hero, of which most players watch six.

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
| Windup of a basic | the same share, at least 3 ticks | down |
| Lifesteal | share of what the target really lost | down |
| Healing under a healing cut | x 60 / 100 | down |
| Stun, root, taunt with tenacity | ticks x (10,000 - tenacity bp) / 10,000 | down |
| Growth | first value + (level - 1) x growth. Quarters and halves are kept as hundredths until the end | down |

- **Why the nearest and not down:** with armor the hits are smaller, and one of Jinwoo's jabs is 40.7. Rounding down took 2% from him and nothing from someone with big hits.
- **Why hundredths of a tick:** Kite shoots every 26 ticks. 3% attack speed would be less than a tick, and buy nothing. Carried on, every point counts. It is the trick of R9.
- **League's growth is a curve** that pays more at later levels [6]. Ours is a straight line: ten levels in twelve minutes are too few to feel the bend.
- What stands **outside** of the damage rule stays as it is: a perfect block takes everything, comes first and rewards what the damage *would* have been. Shields take damage after armor. The execute
  of Dragon Kick looks at the share of health.

### A crit you can see

Each basic adds the hero's crit chance to his **crit meter** when it is released. At 100% that hit is a crit and the meter goes down by 100%. So 25% is every fourth hit, 50% every second one.

- **Shown:** before the crit, his fist or arrow glows, for everyone. A crit can be blocked like any basic, and a player who sees it coming will try.
- The meter runs on minions too, so a good player arrives in a duel with a glowing arrow, and a good enemy knows.
- League itself bends its dice: after hits without a crit the chance goes up [3]. We go the whole way, because our duels last seven seconds, not thirty, and because blocking is the heart of the game.
- Abilities do not crit. One exception is written on the card of Jinwoo's Killing Blow.

## The heroes

**Where the numbers come from.** Every hero gave up health for the armor he now has, so that he is as hard to kill as before: Jinwoo had 1,200 health and has 980 with 25 armor (1,225 against physical
hits). Then two of them were moved a little until our fights came out as they do today. AD, range, speed and all timings are the old ones.

| Level 1, no items, wins in 100 | Jinwoo beats Braum | Jinwoo beats Kite | Braum beats Kite | 3v3: Jinwoo / Braum / Kite |
|---|---:|---:|---:|---|
| Rules of today | 54 | 78 | 22 | 45 / 49 / 56 |
| With stats | 48 | 84 | 18 | 45 / 51 / 54 |

4,500 fights for each duel, give or take 2. 36,000 for the teams, give or take 1.

**One warning for whoever tunes this:** 10 health decided a match-up. With 990 instead of 980 health Jinwoo wins 65 of 100 against Braum instead of 45, because Braum then needs one more hit. Never
change health without measuring again.

**Levels make fights neither shorter nor longer.** From level 1 to 10 a hero gains about 36% health and 11 to 18 armor, together about 50% harder to kill, and 45 to 50% more from
basics.

### Physical or magic, and what each button gains from items

Base damage of every ability grows by **4% of its first value a level**. The ultimate grows by another 12% at level 6 and 25% (in place of the 12) at level 9.

| Hero | Basic | Q | W | E | R |
|---|---|---|---|---|---|
| **Jinwoo** | physical | physical. Each jab 55 **+25% AD**, the cross 200 **+90% AD** | - | - | **magic**: the dragon is fire. 300 **+120% AD** |
| **Braum** | physical | physical. 155 **+70% AD** | - | **magic**. 100 **+8% of his health from items** | **magic**. 170 **+8% of his health from items** |
| **Kite** | physical | physical. 145 **+80% AD**, later targets 95 **+50% AD** | - | - | physical. 310 **+120% AD** |
| **Sable** | physical | magic. 165 **+70% AP** | shield 90 **+40% AP** | no damage | magic. 260 **+100% AP** |
| **Vex** | physical | physical. 2 x 90 **+45% AD** each | - | physical. 100 **+60% AD** | magic. 260 **+110% AD** |
| **Mira** | physical | magic. 140 **+60% AP**. Heal 45 **+25% AP** | heal 70 **+30% AP** | - | magic. 75 **+25% AP** a second. Heal 45 **+15% AP** |

"AD" here means the AD that does not come from the level: items, stacks and specs. Each ability has one share and no more, so a card stays one line.

**The first three heroes are mostly physical**, about three quarters of their damage. Until Sable and Mira are in the game, magic resist is worth little, and we say so on the card of those items. That
is the reason why Braum's charge and Jinwoo's dragon are magic: otherwise armor would be the only right answer.

## Levels: XP, as in League

Gold is spent now, so it cannot also be the level. The ranks of R81 go, and with them "3% damage and 40 health for gold".

| Level | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| XP for this one | 60 | 80 | 100 | 120 | 140 | 160 | 180 | 200 | 220 |
| All together | 60 | 140 | 240 | 360 | 500 | 660 | 840 | 1,040 | 1,260 |
| **Reached at, in our bot matches** | 1:10 | **1:40** | 2:50 | 4:00 | **5:30** | 6:50 | 8:20 | **10:00** | 11:20 |

| Source | XP | Who |
|---|---:|---|
| Melee minion / archer / ram | 12 / 8 / 24 | Every living enemy hero within **12 m**, whoever has the last hit. Alone: all of it. Two get 65% each, three 43% each. League's shares [7] |
| Camp | 48 | Who kills it |
| Hero | 30 + 10 for each of his levels | Everyone with a part in it or within 12 m, the same shares. For each level more than one that he is above you 20% more, below you 20% less, between 40 and 200%. League does it so too [7] |
| Gates, Smith | 0 | They pay in gold and rams |

- A wave is 52 XP. **You get XP without the last hit**, so a beginner who misses falls behind in items, not in levels. That is the softer half of a lead.
- **Death costs XP** without a rule for it: the waves you miss.
- **No skill points.** In League a level is also a choice of which button grows. We leave it out: two choices in a match, the spec at 2:00 and the upgrade at 6:00, are the ones that matter, and all
  buttons grow together.
- **The ultimate:** level 3 instead of the clock at 1:30. It comes at about the same time, but now a player who was driven out of lane gets it later. League's level 6 moment, earlier, because our
  match is shorter.
- **Level up:** max health and health go up by the same amount. A dead hero levels too. A change of spec or of items keeps the share of health, rounded up.
- XP is seen by its owner. The level is seen by all who see the hero, and in Tab as it was last seen.

## Minions, camps, gates and the Smith

Heroes grow, so the world must grow, or a carry would one-shot a wave at 8:00.

| | At 0:00 | Grows | Kind of damage |
|---|---|---|---|
| Minions and rams | as today | health and damage **+4% of the first value each full minute** | physical |
| Fang, Shell | as today (R82) | the same, **+5%** health, +4% damage | physical |
| Ember | as today | the same | **magic**: its bolt is fire. Magic resist has a use in the jungle from the first day |
| Gate, core | as today | shots **+4%**. **Armor 0, and 8 more each full minute.** At 10:00 it takes 56% of a hit | physical |
| The Smith's strike | **15% of max health**, true (180 today is 15% of Jinwoo) | with the heroes | true |
| His return, Forged Guard | 12% of max health, as today | with the heroes | true |
| Fountain | as today | - | true |

- **Unit against unit nothing changes:** only the hits of heroes meet the extra health, so waves push as they were measured (T-051).
- **Why gates get armor and not more health:** the marks at 75, 50 and 25% (R80) stay at 1,800, 1,200 and 600.
- **Items make you quicker in the jungle.** Until now R81 forbade that a lead helps there. With items it cannot be avoided. The growth of 5% keeps a camp at about the same length for a hero who buys at the usual pace.
- Camps now meet a hero with 980 health and 25 armor in place of 1,200 health. Their physical hits hurt as much as before.

## What changes in the papers

| Replaces | With |
|---|---|
| SPEC 05 "no crit, mana, armor, lifesteal", "damage = floor(...)" | The formulas above. Mana and random evasion stay out |
| SPEC 08 "no XP or level curve", R25 (the rank against gates), R81 second half (ranks) | Levels. The death time of R81 stays |
| SPEC 08 "R unlocks at 01:30" | Level 3 |
| SPEC 10, R84: strike of 180 | 15% of max health |
| SPEC 11: health of the six | The table above |
| R82: "a lead must never speed up the jungle" in PACE.md | See above |
| PACE.md, bounty: "we only have gold" | Still true. The bounty counts gold **earned**, never gold in the pocket |

## What is measured and what is thought through

- **Measured:** level 1 of Jinwoo, Braum and Kite against today's rules, the times of the levels, everything about items and specs in the other two documents. All with bots. The bench is throwaway code on
  a copy of main with rules 1.29.
- **Only thought through:** Sable, Vex and Mira. The Smith. Ember's magic (it was physical in the test).
- **Jinwoo's new block is not in it.** The test had his old one of a fifth of a second. T-092 gives him 2.5 seconds, and that changes his numbers. The ticket "Balance again" at the end of `ITEMS.md` comes after it.

## Sources

Read on 23 December 2026, on the League wiki if nothing else is said. Formulas are facts, the numbers for our heroes are our own.

1. https://wiki.leagueoflegends.com/en-us/Ability_haste
2. https://wiki.leagueoflegends.com/en-us/Grievous_Wounds
3. https://wiki.leagueoflegends.com/en-us/Critical_strike
4. Liquipedia, Dota attributes: https://liquipedia.net/dota2/Attributes
5. https://wiki.leagueoflegends.com/en-us/Armor_penetration and https://wiki.leagueoflegends.com/en-us/Armor
6. https://wiki.leagueoflegends.com/en-us/Champion_statistic
7. https://wiki.leagueoflegends.com/en-us/Experience_(champion)
