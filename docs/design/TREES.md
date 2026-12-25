# Two specs for each hero

What a player chooses at 2:00 and 6:00 (T-062, written new in stats by T-095, 23 December 2026). It replaces the skill trees of `SPEC.md` 13, 14, 15 and 37 and the first version of this
page. The stats are explained in `STATS.md`, the items in `ITEMS.md`.

## For Michael: two minutes

Every hero has **two specs now**, and the name says what each one is. Each has a passive that you feel, written in stats, and each pays for it. At 2:00 you choose the spec, at 6:00 one of two upgrades.

| Hero | Spec | In one line | Its passive | It pays |
|---|---|---|---|---|
| **Jinwoo** | **Iron Body** | The tank: "Every punch makes me harder to kill." | Each hit on a hero gives **+2 armor and +2 magic resist, up to 10 times (+20)** | Weaker fists, and only 80% of the attack damage from items |
| | **Killing Blow** | The glass cannon: "If all my fists land, you are dead." | Land all four jabs and the last punch is a **crit for 150%**. 120% of the attack damage from items | 10% less health. One block, one step aside, and the big punch is gone |
| **Braum** | **Vanguard** | The wall: "You have to hit me." | His W **shouts: everyone within 3.5 m must attack him** for 0.7 s. Whoever punches him is **stung**. 10% more armor and magic resist from items | **25% less damage** to heroes, with everything |
| | **Warrior** | The bruiser: "The longer this goes, the worse for you." | **Rage:** each hit he gives or takes gives **+3 attack damage, up to 10 times (+30)**. At full Rage his Sweep heals him | A little less health, and no cover behind the shield |
| **Kite** | **Hunter** | The snowballer: "Three heads. Then three more." | **The hunt:** each different enemy she helps to bring down gives a head, **+5 attack damage**. All three: **+20 for good**, and a new hunt begins | Shorter reach. When she dies, she loses her last head |
| | **Longbow** | The safe one: "You will not even get near." | Reaches **7.75 m** instead of 7 and has 6% more attack damage | Shoots 10% slower, leaps shorter, weak up close |
| **Sable** | **Flood** | "This whole place is mine." | Everything is wide. Each enemy she hits brings her buttons back sooner | Each hit does less |
| | **Lance** | "You. Only you." | One hard, thin shot. Hits on the same enemy eat his magic resist | It can be blocked, and does nothing to minions |
| **Vex** | **Hit and Run** | "In, hit, gone." | A second after the leap Vex is back where it began | The leap hits much weaker |
| | **Executioner** | "In. One of us dies." | The less health they have, the harder every hit. A kill makes the leap ready again | Less health, no way back |
| **Mira** | **Healer** | "Stay close to me and you live." | Strong heals. Whoever is healed gets armor and magic resist | Weak bolts, and no more swapping places |
| | **Battlemage** | "I am the danger." | Every third bolt that hits bursts | Heals nobody, not even herself |

**Your ideas, and what became of them:**
- "+2 defense, stacking up to 10" is Iron Body, word for word.
- Asura is gone. **Killing Blow** is what the spec does, and what it is called.
- Taunt and thorns are Vanguard. The taunt can be escaped: he raises the shield 0.4 seconds before he shouts, and whoever dashes out is free.
- The heads are as you said, with **one change:** every single head pays a little at once. With our bots only 6 of 100 Hunters finish a full hunt in a match. If only the full hunt paid, the spec
  would do nothing for nearly everybody.
- The same enemy does not count twice in one hunt. So nobody farms the weakest player. She has to go for the strongest too.

**Can Killing Blow kill you with one button? No.** Hundred Fists alone never kills a healthy hero of his level, with everything we recommend him to buy. Four jabs, the punch **and** the dragon do, from about 6:00 on. You can block one jab, and then he
does not.

**Is one of them simply better?** We measured two things, and they do not agree, so here are both. In **whole matches** every spec wins between 44 and 56 of 100. In **fights to the last man** the ones who last are ahead: Iron
Body wins about 60 against Killing Blow, Vanguard 56 against Warrior. That is their job. Killing Blow and Warrior make up for it between the fights. Of Sable and Vex only the kits are in the game, and Mira is not: **their trees are only thought through.**

---

## For builders

### The rules for every spec

1. **Written in stats.** Armor, attack damage, haste. Never "tougher" or "stronger".
2. **It scales with items.** Each spec changes what an item is worth to this hero, so that the same shop gives two different builds.
3. **It pays, and you feel the price** in the first fight after 2:15.
4. **One of the two works alone.** Vanguard and Longbow are made for friends, so Warrior and Hunter are the other choice. The one that works alone stands **left**, and left is taken when the time is up.
5. **An upgrade answers something:** runners, blockers, stuns, groups. It is never only "more damage".
6. **Hits on heroes only** fill layers, Rage, the chain and the hunt. A spec neither pays nor costs in farm: against minions, camps and gates Hundred Fists does 4 x 55 and 200 in both specs, and Vanguard does full damage. We
   learned this the hard way, see "Why Killing Blow won too much".
7. The enemy sees the spec on the body and in Tab, and knows from it what to do.

### When

| Moment | Rule |
|---|---|
| 2:00 to 2:15, 6:00 to 6:15 | Pick with 1 or 2, or click. Final. Your team sees it at once, the enemy does not, or whoever waits longest would win the choice |
| 2:15, 6:15 | All picks begin and are shown to all. Who is in a cast changes after it (R29). No pick: left |
| Max health changes | The rule of `STATS.md`: less only cuts off what is above it, more gives only what is above the highest maximum of this life |
| Cooldowns, shots and zones already out | Cooldowns as in T-043. What is out keeps its old numbers |

Clock and not level, on purpose: a team that is behind must not also choose later. Below, ticks are 30 a second, and "from items" means the part of a stat that does not come from hero and level.

### Jinwoo

Base for comparison: Q does 4 x 55 and a cross of 200, on the ticks 5, 14, 23, 32 and 48.

| | **Iron Body** (left) | **Killing Blow** (right) |
|---|---|---|
| Stats | AD from items counts **80%** | Health of his level **-10%**. AD from items counts **120%** |
| Passive | **Iron layers:** each basic and each punch of Q that hurts a hero gives a layer, a blocked hit of a hero gives one too. **+2 armor, +2 magic resist** each, at most **10**. All fall off 4 s (120) after the last one | **The chain:** counted for each hero and each Q. If all four jabs hurt him, the cross is a crit of **150%**, always: Dead Eye does not raise it, and the bonus for a good block (R117) does not multiply it. A blocked or missed jab breaks it, a shield does not |
| Q on heroes | 4 x **46**, cross **150 + 40% of his armor and magic resist from items**. Timing as base | 4 x **52**, cross 200, on **4, 11, 18, 25 and 37**, free on **45**. With the chain the cross does **300** |
| Q on everything else | 4 x 55, cross 200 and the same share | 4 x 55, cross 200 |
| W, E, R | base | base |
| Upgrade 1 | **Mountain:** with all 10 layers, slows, stuns, taunts and pushes do nothing to him. *Against control* | **No Escape:** the cross reaches **4.7 m** (3.2). *Against runners* |
| Upgrade 2 | **Reversal:** a blocked hit of a hero gives all 10 layers at once. *Against burst* | **Next!:** a part in a kill makes Q ready at once. *Against groups* |
| Grows with | Armor and magic resist, twice: he lives longer, and the cross hits harder | AD, crit damage, haste |
| How to beat him | Walk away for 4 s. Come before the layers are up. Armor penetration | Block one jab. Leave the cone for one jab. Stun him before tick 37 |
| What is seen | Gold plates on the forearms, one for every two layers | Red streaks that get brighter with each jab, dark when the chain breaks |

With the held block (T-092) Reversal rewards the first parried hit, and the ones after it only keep the layers alive.

**How hard one button hits.** All five punches on a healthy Kite, share of her health. In brackets with the largest bonus that a held block gives (+40% on the jabs):

| Killing Blow at | Hundred Fists alone | with Dragon Kick |
|---|---:|---|
| 6:00, recommended build | 63% (74%) | dead |
| 10:00 | 65% (77%) | dead |
| 15:00 | 73% (87%) | dead |
| The whole recommended build, both level 10 | 80% (94%) | dead |

In the last line 57 health are left. With 175% instead of 150% it killed, so 150% is as far as it goes. T-118 has this as a test on the real formulas: the recommended build at every level, one level ahead, and also **any** four or
five damage items, right after a perfect block, against every hero with and without a spec. For that, Counterweight and Ambusher's Knife do not add up on one hit (`ITEMS.md`, T-122). Vex as Executioner, with 6% less
health, is in the test since Vex has a kit (T-137), and lives too.

### Braum

Base: Q 155 in 110 degrees with a slow, W a block and then 35% less from the front for 0.8 s, E 4 m, 100 and a stun of 15 ticks.

| | **Vanguard** (right) | **Warrior** (left) |
|---|---|---|
| Stats | **-25% damage to heroes** with basics and abilities. Full damage to everything else. Armor and magic resist from items count **110%** | Health of his level **-4%**. Q gets **90%** of the AD from items (70) |
| Passive | **Sting:** whoever hits him with a basic takes **10 + 10% of all his armor** as magic damage. It never kills | **Rage:** each hit on a hero and each hit from a hero gives **+3 AD**, at most **10** (+30), for 5 s (150). With 10, Sweep heals him for **60%** of the damage it does to heroes |
| W | **"Come here!":** as base, and on tick **12** a shout: every enemy hero within **3.5 m** is **taunted** for **20** ticks. Cooldown **360** (300) | Only the block. **No cover** after it, and no slow walk |
| Q, E, R | base | base |
| Upgrade 1 | **War Cry:** the shout reaches **5.0 m**. *Against archers and groups* | **Shieldsplitter:** Sweep goes through a guard with **35%** of its damage. *Against blockers* |
| Upgrade 2 | **Unbreakable:** for each hero he taunts he gets a shield of **8% of his max health** for 3 s (90). *Against burst* | **Relentless:** each basic that hurts a hero brings Shoulder back **2 s (60)** sooner. *Against runners* |
| Grows with | Armor, magic resist, health | AD, health, haste |
| How to beat him | Dash out while he raises the shield. Abilities instead of basics. Still Soles | Do not trade blows for long. Hit, leave, come back after 5 s. Healing cut |
| What is seen | Shield high, and a ring on the ground of the size of the shout, from the first tick | The shield glows more with each hit |

**Taunt, a new state.** The victim walks to the one who taunted him and hits him with basics. No orders, no casts. A running cast ends as with a stun, and so does a dash. Tenacity makes it shorter. An open guard stays open
and does not stop the shout: it is a voice, not a blow. A newer taunt takes the place of an older one. It ends when Braum dies or gets out of sight. It ends a recall. Minions do not care.

### Kite

Base: arrow 76 at 7 m, Q 145 at 10 m, E 3.8 m and then one arrow with 1 m more.

| | **Hunter** (left) | **Longbow** (right) |
|---|---|---|
| Stats | Attack range **6.5 m** (-0.5) | Attack range **7.75 m** (+0.75), **+6% of all AD** for arrows, **-10% attack speed**, windup **9** (6). To targets within **3.5 m** arrows do **80%** |
| Passive | **The hunt**, below | The range is the passive. It ends short of the lane: the brush is 8 m from the road (R114), so nobody shoots minions from inside it |
| Q | base | reaches **13 m** |
| E | After the leap the next arrow is ready at once, no longer reach. Each arrow that hurts a hero brings the leap back **2 s (60)** sooner | **3.0 m**, no longer reach |
| Upgrade 1 | **Twin Arrow:** the arrow after a leap brings a second one for **50%**. A guard stops only one. *Against blockers* | **Nail:** Q slows the heroes it hits by **30%** for 1 s (30). *Against who jumps on her* |
| Upgrade 2 | **Blood Trail:** she runs **20% faster** towards an enemy within 10 m whose head is still missing. *Against runners* | **Eagle Eye:** arrows from **7 m or more** ignore **20%** of the armor. *Against tanks* |
| Grows with | Attack speed: more arrows, more leaps. The AD of the hunt makes crits and lifesteal better | AD and crit: few arrows, each one counts |
| How to beat her | Take a head back: kill her. Do not let her find you alone | Get close. One dash is enough |
| What is seen | Short bow, green trail, her trophies on the belt | A bow taller than she is, a long blue draw line |

#### The hunt, in full

| Question | Rule |
|---|---|
| What is a head? | A kill of an enemy hero **or a part in it**: damage, slow, root or stun in the last 8 s, the same rule as for assists. She must be alive when he dies |
| Which ones count? | Each of the three enemies **once in a hunt**. Killing the same one again pays gold as always, but no head |
| What does a head give? | **+5 AD** at once |
| All three? | The hunt is over: the three heads become **+20 AD that stay for the whole match**, and a new hunt begins with three missing heads |
| The cap | **Three hunts: +60 AD.** That is worth 1,200 gold, one and a half items. After it there are no more heads |
| When she dies | She loses **the last head** of the running hunt. Finished hunts are safe. The head goes to nobody |
| Kills before 2:15 | Do not count. Otherwise the first kill of the match would make the choice |
| Two die on one tick | Both count, the lower seat first. If she dies on that tick too, she gets none, and loses her last one |
| A bot in the seat of a leaver | Counts like the player |

**How it is shown.** Three small portraits of the enemies above her buttons. A missing one is bright, a taken one is dark with a mark through it. A finished hunt is an arrow of gold beside them. On her belt hangs a small
mask for each head: masks and not real heads, it should be cool and not bloody. **The enemies see the same signs** in Tab and on her body. Kills are public, so this betrays nothing. The one whose head is the last missing one gets
a small bow beside his own portrait. He knows what she wants.

**How the enemies answer.** Kill her: she loses a head, and her bounty (R88) is high by then. Do not walk alone when yours is the last one. Let the tank go first: to finish the hunt she must bring him down too. And use
the first minutes, in which she has the shorter bow and no heads yet.

**What it is worth.** In fights of three against three at 10:00 with the same items, her team wins 48 of 100 with no hunt finished, 56 with one, 64 with two and 67 with three. With the bots she takes 1.8 heads in a match. People probably kill more than our bots do, so watch the cap first.

**What we learned from.** Rengar's necklace in League: a trophy for each takedown, one lost on death [20]. League's hunter runes: stacks for each *different* enemy champion [21]. Mejai's Soulstealer: power for kills, and ten
stacks gone with a death [22]. **Ours** is that the set has to be full, that a new one then begins, and that the enemies see whom she still needs.

### Sable, Vex, Mira (T-149)

Alive and measured with bots. The numbers here are the ones in the game.

| | Stats and passive | Buttons (base in brackets) | Upgrade 1 | Upgrade 2 | Pays |
|---|---|---|---|---|---|
| **Sable: Flood** (left) | **Undertow:** each hero an ability hits brings her other buttons back 1 s sooner, at most 3 s a cast | Q 8 x **3.0 m** (1.6). E radius **3.5 m** (2.5). R radius **5 m** (4) | **Riptide:** who stands in the glyph when Q hits is rooted for 0.6 s | **Dam:** the glyph is a wall of 3 m for 1.5 s, no slow | All her damage -20% |
| **Sable: Lance** (right) | **Pierced:** each hit on the same hero takes **6 magic resist** from him for 5 s, up to 3 times (-18). AP from items counts **110%** | Q is a shot: 10 m, 0.6 m wide, **205** (165), first hero, passes through minions. E is a trap: 1.5 m, ready 0.6 s after the press, waits 3 s and roots the first hero for 0.7 s, then it is gone. R radius **2 m** (4), **340** (260) | **Second Lance:** after a Q that touched a hero one more for half, within 2 s | **Long Lance:** 14 m, but 0.5 s to throw | Q can be blocked and does nothing to minions |
| **Vex: Hit and Run** (left) | **Ghost step:** +30% move speed for 1 s after the way back | E does **80** (100), and 1 s after arrival Vex is back at the start, unless stunned or rooted | **Patience:** a second E chooses when, at the latest after 2 s | **Slip:** the way back shakes off slows, and a root does not stop it | The leap hits 20% weaker. Health +8%, or he could not stay in a fight that he always leaves |
| **Vex: Executioner** (right) | **Smell of blood:** all damage **+1% for each 3% of health** the target is missing, up to +25%. AD from items counts **110%** | E uses up the mark for **160** (100). If that hero dies within 3 s, E is ready | **Arc:** the hit also marks the nearest other hero within 3 m | **Bleed:** 30% of the hit comes again over 3 s, and no block stops that | Health -6%. W no longer shakes off slows |
| **Mira: Healer** (right) | **Blessing:** whoever she heals gets **+5 armor and +5 magic resist** for 4 s, up to 2 times (+10) | Q **60** (140), heals the first friend for **65** (45). R **50** (75) a second. The beacon does not swap: a second E uses it up and heals **80** within 3 m, herself too | **Echo:** half of it again after 1 s for those still there | **Far Song:** 4 m, and it removes slows | Weak bolts, no way out |
| **Mira: Battlemage** (left) | **Charge:** each bolt that hits a hero is a charge. The third bursts: **60 + 40% AP** in 2 m, and she runs 20% faster for 1 s | Q **165** (140). A swap leaves a burst of **100** where she stood. R **110** (75) a second | **Backdraft:** the bursts also slow by 30% for 1 s | **Overload:** the first Q within 2 s of a swap goes through a guard with half | No healing at all, W too |

**Gone:** Hammer, Warden and Guide. Two jobs for each hero are enough to choose from, and nobody has to learn fifteen of them. Warden's leap to a friend is a good idea for a later hero.

## Alive since T-130

All twelve builds of Jinwoo, Braum and Kite play in a match (rules `relay-1.45`, protocol 15). What a spec does stands in `Sim/Specs`, and there alone. The match only asks it:

| Where | What |
|---|---|
| `SpecKits` | The kit with the numbers of the spec: reach, ticks, cooldowns. `HeroState.Def` is always this one, so bots, client and tools read it without knowing of specs |
| `SpecStage` | The choice, the taunt, the shout, Blood Trail, heads and gifts of a kill |
| `SpecHits` in `CombatStage` | Before, blocked and after for every hit of a hero on a hero. Stings and what a Sweep gives back come after the last hit of the tick |
| `Verb.Choose` | 1 and 2 are the specs, 3 and 4 the upgrades. `TeamView.SpecsOf` is the only place that tells of a pick, and it asks `SpecChoice.KnownTo` |
| `MatchSpecs` | Reads all this for the window of T-117 |

**Open:** no items yet (T-123), so what a spec does to them could not be measured. Attack speed of the sheet comes with T-112: until then the slower bow of Longbow stands in `SpecKits`. The chain is a sure crit whatever chance does
elsewhere (T-127). Sable, Vex and Mira are below. An arrow that flies when a spec begins hurts by the new numbers. Orders during a taunt are lost.

Measured without items. **Matches:** 900 of regular and 900 of strong bots, who choose by chance. It counts only when the same hero had the other spec on the other side (about 450, give or take 5). **Fights:** three against three to the end, 6,000 for each number,
give or take 1.3, same specs for the other two.

| | Regular bots | Strong bots | Fight at level 3 | 5 | 7 | 10 |
|---|---:|---:|---:|---:|---:|---:|
| Iron Body : Killing Blow | 50 : 50 | 50 : 50 | 55 : 45 | 55 : 45 | 56 : 44 | 56 : 44 |
| Warrior : Vanguard | 49 : 51 | 51 : 49 | 46 : 54 | 46 : 54 | 44 : 56 | 45 : 55 |
| Hunter : Longbow | 54 : 46 | **58 : 42** | 48 : 52 | 51 : 49 | 50 : 50 | 51 : 49 |

Everything is within 40 to 60. Hunter with strong bots is the one to watch. The fights had no kills that count for the hunt or for *Next!*, because they are played without a field. The matrix of the plain heroes did not change. With specs it finds only new cases
of flags that it knows (one tick decides, a shot after death), and nobody has judged them yet: that is ticket G below.

### Sable, Vex and Mira (T-149)

The same way as the first three: `SpecKits` has the buttons, `SpecRules` the rules, `SpecHits` asks them at every hit. New beside it: `SpecBursts` (bursts, bleeding, Arc), `Songs`, `Lances` (the second lance is a
charge of Q for 2 s), and the way back of Vex, which is a beacon that he goes to by himself. So everybody who sees the place knows where he will be.

**Fights** of three against three to the end, 12,000 at each level, everybody with a hero and a spec by chance, give or take 1. **Head to head:** the same hero with the other spec and the same friends, 3,000.

| | Level 5 | Level 10 | Head to head at 5 | at 10 |
|---|---:|---:|---:|---:|
| Flood : Lance | 54 : 56 | 55 : 58 | 42 : 58 | 44 : 56 |
| Hit and Run : Executioner | 42 : 42 | 42 : 41 | 51 : 49 | 52 : 48 |
| Battlemage : Healer | 54 : 53 | 55 : 52 | 46 : 54 | 45 : 55 |

In the same fights the six specs of the others win 45 to 54. Nothing is outside 40 to 60. Vex is low without a spec too (38 and 39, with Sable and Mira among his foes), so that is his kit. No button of the Executioner kills a healthy
hero, with any five items (`OneButtonTests`).

**Open:** no items in these fights. **Whole matches** were measured only before the last numbers and without Sable. The bots choose by chance. The healing cut does nothing to the song yet, it waits for T-131.

## What our simulation says

The two benches are explained in `ITEMS.md`. Builds are the recommended ones. Jinwoo's held block and quick dragon (T-092) are in it.

### Whole matches

Wins in 100, each hero in one spec against the same hero in the other one. 960 matches of each kind of bot, give or take 3.

| | Regular bots | Strong bots |
|---|---:|---:|
| Iron Body : Killing Blow | 49.5 : **50.5** | 44.5 : **55.5** |
| Vanguard : Warrior | 47 : **53** | 47.5 : **52.5** |
| Hunter : Longbow | 47.5 : **52.5** | 49 : **51** |

**Our limit is 55. Killing Blow is right on it with strong bots**, everything else is inside.

### Fights to the end

Three against three with Jinwoo, Braum and Kite on both sides, wins in 100. 12,000 fights for each time, give or take 2.

| | 6:00 | 10:00 | 15:00 |
|---|---:|---:|---:|
| Iron Body : Killing Blow | **58** : 42 | **64** : 36 | **64** : 36 |
| Vanguard : Warrior | **55** : 45 | **56** : 44 | **58** : 42 |
| Hunter : Longbow | 49 : **51** | 48 : **52** | 48 : **52** |

**These two tables are not one number.** We do not average them any more: a spec that wins every match and loses every fight would look fair. A fight to the end asks who is left standing, and Killing Blow is made to kill one and
leave. A match also asks who is quick between the fights. The limit of 55 is for whole matches.

### Why Killing Blow won too much

In the last version he won 58 to 68 of 100 whole matches. We took it apart, one change at a time, 480 matches each:

| What we changed | Killing Blow after it |
|---|---:|
| Nothing, the version with 250% | 58 to 68 |
| The big punch down to 150% | 57 to 59 |
| Tempo of his Q, shares of attack damage, builds, upgrades | no difference we could see |
| **Q on minions and camps the same in both specs** | 56 |
| Iron Body's fists up a little (42 to 46, 125 to 150), Killing Blow's health from -6% to -10% | **50 to 55** |

The rest after the big punch was **farm, not fighting**: his Q cleared camps faster, and he had 2,470 gold where Iron Body had 2,150.

### One against one, with items, wins in 100 of the row

1,800 fights a cell, give or take 3. First number at 6:00, second at 15:00.

| | Iron Body | Killing Blow | Vanguard | Warrior | Hunter | Longbow |
|---|---:|---:|---:|---:|---:|---:|
| **Iron Body** | - | 77 / 81 | 78 / 99 | 36 / 53 | 89 / 68 | 100 / 96 |
| **Killing Blow** | 23 / 19 | - | 70 / 91 | 7 / 24 | 60 / 40 | 91 / 80 |
| **Vanguard** | 22 / 1 | 30 / 9 | - | 1 / 0 | 66 / 2 | 98 / 45 |
| **Warrior** | 65 / 47 | 93 / 76 | 99 / 100 | - | 50 / 10 | 99 / 59 |
| **Hunter** | 11 / 32 | 40 / 60 | 34 / 98 | 50 / 90 | - | 25 / 29 |
| **Longbow** | 0 / 4 | 9 / 20 | 2 / 55 | 1 / 41 | 75 / 71 | - |

- **Nobody beats everybody.** Warrior is the best duelist against fighters, and late he gets shot by Hunter. Hunter loses to Longbow. Longbow loses to whoever reaches her.
- **Killing Blow is no duelist.** He loses to a fighter who stands there and blocks. He is for the one who does not look.
- **Alone, Vanguard wins nearly nothing late.** That is what "really gives up damage" means. In a team he is one of the two best. In a lane of his own he holds the gate, he does not win it.
- **Longbow alone in the open is easy prey.** With friends in front she is the better archer. That is her price.

### The upgrades, three against three at 10:00

| | | | |
|---|---:|---|---:|
| Mountain | 63 | Reversal | 66 |
| No Escape | 36 | Next! | 35 |
| War Cry | 56 | Unbreakable | 58 |
| Shieldsplitter | 43 | Relentless | 43 |
| Twin Arrow | 47 | Blood Trail | 49 |
| Nail | 51 | Eagle Eye | 54 |

12,000 fights, give or take 2. Compare within a pair: nothing is far ahead. How the two pairs of a hero compare is the table of the fights above.

### What is not proven

- **Iron Body is far ahead in fights to the end** (64 at 10:00) and level in whole matches. People fight more than our bots. If he feels unbeatable, his fists go down again first.
- **Vanguard's bots shout whenever two enemies are near.** People will wait for the right moment. He could be stronger than here.
- **Some upgrades are nearly equal.** Our bots may not use them well enough to show a difference.
- Twin Arrow was measured as one arrow with 150%, not as two. Braum's Rampart does not exist. Mountain did not stop taunts in the test.
- Nobody played it. Whether a spec **feels** like another hero, only a player can say.

## What others do, and what went wrong

| Game | What they do | What happened | What we take |
|---|---|---|---|
| **Dota 2, facets** | From May 2024: choose one version of your hero before the match [1][2] | For most heroes one was clearly better, some were picked over 95 times in 100 [2]. All removed in March 2026 [1][3]. We found no reason in Valve's own words | Few trees, each for another job, and a pick rate we watch |
| **Heroes of the Storm, Varian** | One choice makes him a tank or one of two fighters. In 2016 the tank got 50% more health and attacked 25% slower, one fighter 75% more damage for 10% less health [4] | In 2022 a player cited 74 in 100 for the tank. Others blamed teams that lacked one [5] | The nearest model for give and take. The warning: if the team needs a tank, the choice is already made |
| **Heroes of the Storm, talents** | Made for each hero. The right one depends on map, enemies and own team. Everyone's picks are in Tab [6] | A talent that nearly everyone took was cut [7]. For another, moving it into the base hero was one idea [8] | If everybody takes it, it is no choice |
| **League, Kayn** | Becomes a bruiser or an assassin during the match, by whom he hits: melee or ranged [9] | In his first weeks the bruiser was the usual choice, and most dismissed the assassin [9] | The same pair as Jinwoo's. Our numbers lean the same way, so watch it |
| **League, mythic items** | One big item that shapes the build | Removed: by Riot's estimate only about half of the champions were well served [10] | Made for each hero, not one system for all |
| **Smite 2, aspects** | A god may give up a core part of the kit for another one: healing for health, or healing for damage [11] | - | The clearest give and take. Our Lance and Battlemage work like that |
| **Predecessor, augments** | One of three for each hero, before the match. Some cost something: 85% less cooldown for 60% less damage [12] | - | Three can work, with the price in plain sight |
| **Overwatch 2, perks** | Two small choices in a match. The goal: none always right, none always wrong [13] | Perks that only strengthened what a hero did anyway, or felt passive, were replaced [13] | Rule 3 above |
| **Battlerite** | First one choice each round, then five before the match, later items between rounds [14][15] | Good combinations had to be planned rounds ahead, so there was less choice than it seemed [15] | Two moments, and no upgrade that needs a plan |
| **Lost Ark, Breaker** | Two ways to play one class: one with a big shield, in front of the boss, the other without it, free to strike from any side [16] | - | Jinwoo's compass: hard to move, or fast and exposed |
| **World of Warcraft** | Trees full of small percentages | Its designers called them beyond repair. With plain numbers there is nearly always one right answer [17][18] | No tree of percentages |
| **Deadlock** | Upgrades of an ability without a fork, says a player who proposed one [19] | Another player feared that all would copy the best path [19] | Nothing to borrow here |

**Borrowed:** bruiser or assassin from Kayn, health against damage from Varian, giving up a core part from Smite 2, picks in Tab from Heroes.
**Ours:** the chain that one block breaks, Rage that also grows from hits taken, the hunt, a mage who chooses between "wide and unblockable" and
"hard and blockable", and the secret spec with the open answer.

## What T-043 must change

The rules in `Sim/Choices` know two sides, and that is right again. A pick works as soon as it is made, and that is not.

| Today | Change |
|---|---|
| `Apply` works from the pick on | `Apply` gets the tick and does nothing before the deadline of that tier |
| Nothing says who may know a pick | The own team at once, the enemy from the deadline on. The snapshot filter must hide it |
| Default is the left one | Stays |

Tests that change: `First_pick_is_final` and `Waits_for_the_cast` (takes effect at the deadline). New: secrecy. SPEC 37 keeps **42** versions: 6 heroes, 12 specs, 24 upgrades.

## Tickets that follow

After ticket C of `ITEMS.md`, because everything here is written in stats.

| | Ticket | Owns | Proof |
|---|---|---|---|
| A | **A secret pick.** The table above | `Sim/Choices/**`, its tests | the new cases above |
| B | **A pick changes the hero.** An order for the pick, stats and buttons of a hero may change in a match, share of health, cooldowns, replay, snapshot | `Sim/World/HeroState.cs`, `Sim/Loop/**`, `Game/Packages/com.relay.protocol/**` | a pick while dead, in a cast, after a reconnect. The enemy's snapshot shows nothing before 2:15 |
| C | **Jinwoo's specs.** Layers, chain, reach of the cross. How many layers a parry gives with the new block | `Sim/Heroes/Jinwoo/**`, `Sim/Casting/**`, `Sim/Combat/**` | layers fall on tick 120, a block breaks the chain, a shield does not |
| D | **Braum's specs.** Taunt as a state, sting, Rage | `Sim/Heroes/Braum/**`, `Sim/Casting/**`, `Sim/Combat/**`, `Sim/Movement/**`, `Sim/World/Effects.cs` | every way a taunt ends, two Vanguards at once, taunted behind a wall, a sting never kills |
| E | **Kite's specs.** The hunt, arrows that bring the leap back, weak up close, second arrow | `Sim/Heroes/Kite/**`, `Sim/Projectiles/**`, `Sim/Combat/**`, `Sim/Match/TakedownRules.cs` | each row of the hunt table |
| F | **The choice and the stacks on the screen.** Two cards with gives and pays, keys 1 and 2, layers, Rage, heads, ring of the shout, bow sign | client, Unity (PC) | Michael plays it |
| G | **The matrix with specs** | `Tools/Relay.Tools/**` | every flag has a verdict |
| H | **Sable, Vex, Mira**: each kit first, then the specs, one ticket for each hero | one hero each | measured as here before the numbers are fixed |

A, then B. Then C, D and E one after another, because all touch `Sim/Combat`. F after B. G after C to E. Measuring with whole matches is ticket H of `ITEMS.md`.

**When is a spec right?** Each is picked 30 to 70 times in 100 and wins no more than 55. Outside of that, change the price first and the gift second.

Rulings to add: this page replaces the trees in SPEC 12 to 15 and 37 and their lines in 38. The secret pick replaces "apply before the next new cast" in SPEC 15 and narrows R8 and R29.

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
20. League wiki, read on 23 December 2026: https://wiki.leagueoflegends.com/en-us/Bonetooth_Necklace
21. Told by Dot Esports, 2022: https://dotesports.com/league-of-legends/news/new-league-of-legends-rune-treasure-hunter-replaces-ravenous-hunter-on-pbe
22. League wiki, read on 23 December 2026: https://wiki.leagueoflegends.com/en-us/Mejai%27s_Soulstealer
23. League wiki, Rammus, for the taunt and the sting: https://wiki.leagueoflegends.com/en-us/Template:Data_Rammus/Puncturing_Taunt and https://wiki.leagueoflegends.com/en-us/Template:Data_Rammus/Defensive_Ball_Curl
