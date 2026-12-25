# Items and the shop

What gold is for (T-095, 23 December 2026). The stats are explained in `STATS.md`, the specs in `TREES.md`.

## For Michael: two minutes

**Gold buys items, items give stats, and every full item has a passive that does something you can feel.** Structure from League, names and passives our own.

- **Where:** at your fountain, or while you are dead. B takes you home in 5 seconds, as built.
- **Slots:** 6, as in League: one for boots, five for items.
- **Prices are League's own** (R124): parts from 250 to 600, middle parts around 900, boots 900 to 1,250, full items 2,200 to 3,500. Whoever knows League knows ours.
- **Our gold is League's times 2.5,** everywhere the same factor, because our match is half as long and the map pays less. So the items come at the same share of the match as in League.
- **One key.** V buys the next thing of the build we recommend for your hero and spec. You never have to open the shop. Whoever wants to think opens it with P.
- You start with 500 gold, as in League: one part, or simple boots and a bit.

**How fast it goes** (regular bots, 960 whole matches, the boots before the first full item):

| | First full item | Second | Third |
|---|---|---|---|
| Half of those who get it have it by | 5:34 | 9:41 | 12:32 |
| How many get that far | all | all | 71% |

So nobody fills all six slots. **Your first item says who you are, the second is your answer to them, the third finishes the match.**
**Finishing an item is the moment you feel.** Parts alone are weak on purpose: whoever only collects parts loses.

**20 items and 4 boots.** The ones with a passive you will talk about:

| Item | Does |
|---|---|
| **Counterweight** | Block a hero's hit, and your next hit takes 8% of his whole health with it. The item for a good W |
| **Nettle Mail** | Whoever punches you is stung, and heals 40% less |
| **Dead Eye** | A quarter of your hits crit, by luck as in League, and a crit does 230% |
| **Nightstep Cloak** | Help to kill someone and your dash is ready at once |
| **Unfallen Sash** | Almost dead? A shield jumps up |

**What your wish costs, plainly:**
1. **A lead can snowball.** In our first version, among strong bots, the team ahead at 8:00 won 77 of 100. Now it is 59 to 60, and at 10:00 it is 64 to 67. That is about what we want. What holds it: gates that get armor
   with time, your bounty (R88), and levels that come without last hits. People use a lead better than bots do, so we watch this one first.
2. **The first full item takes five and a half minutes.** Until then there is something to buy on every trip: a part, the boots at about 3:00, middle parts, then the item.
3. **Shopping takes time:** about 20 seconds for a trip, most of a wave. That is a decision, and a good one: go home now, or stay and lose nothing.
4. **Work:** it is the biggest new system since the lanes, eight tickets, two of them begun. The list is at the end.

**What you decided on 23 December:** crits are luck, as in League (R123). Prices and gold are League's (R124). "Killing Blow" stays.

---

## The shop

| Rule | Ours | Where it comes from |
|---|---|---|
| Where | Middle of the hero within 4 m of the middle of his fountain, or dead. Looking is possible everywhere | League: near the shop [1]. Wild Rift: only in the fountain [2]. Mobile Legends lets you buy anywhere [3] |
| Why not anywhere | Going home is the only moment in which a lane is open, and the reason why B exists. Without it, gold becomes stats in the middle of a fight | |
| Start | 500 gold on the clock at 0:00, passive gold from 0:10 as before | |
| Slots | 1 for boots, 5 for items. A part takes a slot until it is built in. Two boots are not possible, nor the same full item twice. Parts can be bought twice | League's six |
| Building | An item costs its price minus everything of it that you own, at any depth: a Heart Stone counts for Slowheart alone or inside a Great Heart. These parts leave your slots, and none is counted twice. So the order is free | League. Three steps: part, middle part, item. What is left when all parts are there is the price of putting them together |
| Selling | 70% of the price, rounded down | League [1] |
| Undo | Takes back purchases and sales in reverse order, at full price, until you leave the fountain, return to life, are hurt, attack or cast. What you buy while a blow or a cast of yours runs counts for it and stays bought. Health never comes back twice (`STATS.md`, "When max health changes") | League [1] |
| Buttons on items | **None.** Every item is passive | Four abilities, a recall and a claim are enough. Wild Rift allows one [2]. In League, items with buttons "warp" how a hero is played, and Riot took some out again [4] |
| Potions, wards | None in the first version | We have no wards at all, and camps, levels and the fountain are the healing |
| Mistakes | A purchase that does not work says why: not at home, too little gold, slots full, you have it already | |

**Who sees what.** Your gold is seen by you and your team, as gold is today by its owner (R92). Items are shown in Tab: your team's always, an enemy's **as they were when your team last saw him**. As in
League. So a purchase betrays nothing, and nobody has to guess for long.

**The bounty** (R88) counts gold earned, never gold spent.

## Gold and prices

**The rule (R124):** a price is League's price. Everything that pays gold pays League's amount times **2.5**. This one number is `GoldRules.LeagueTenths`. Whoever wants items earlier or later changes it and nothing else.

**Why 2.5 and not 1:** League's first item needs 3,000 gold and comes after 12 to 13 minutes, when our match is nearly over. A match half as long asks for twice the gold. The rest is our map: two lanes and three heroes, so fewer minions
and no dragon, no baron, half the camps, eight gates less. Factor 3 brought the first item at 3:54, too early by League's share, and the team ahead at 10:00 then won up to 76% among strong bots.

**What pays, all times 2.5**

| | League | Ours | Source |
|---|---:|---:|---|
| At the start | 500 | 500, not multiplied: it buys the same first part | [8] |
| For nothing, in 10 seconds | 20.4 | 51 | [8] |
| Melee minion, archer, ram | 20, 14, 50 | 50, 35, 125 | [9] |
| A minion somebody else kills beside you | 0 | half | our own (R78) |
| Camp | about 90 | 225 | **from memory, not looked up** |
| Hero | 300 | 750 | [10] |
| Help with a kill, all together | half | half, 375 | [10] |
| Most a hero can be worth | 1,000 | 2,500 | **from memory, not looked up** |
| Quarter of a gate, shared | 120 a plate | 300 | [11] |
| Fall of a gate, for each hero | 300 for the first turret, once | 250, every gate | [11] |

The bounty (R88) works as before, with all its numbers times 2.5 over League's: no bounty below a lead of 250, shutdowns up to 1,750, never less than 125 for a kill.

**When items come, as a share of the match**

| Full item | League | Share there (28 minutes) | The same share of ours (14:30) | Ours, regular bots | Strong bots |
|---|---|---:|---:|---:|---:|
| First | 12 to 13 min [12] | 0.44 | 6:20 | **5:34** | 5:36 |
| Second | 16 to 20 min [13] | 0.64 | 9:20 | **9:41** | 9:46 |
| Third | no source, about 24 min | 0.86 | 12:30 | **12:32** | 12:35 |

The second and the third are where League has them. **The first is still about 45 seconds early.** Before the boots came first (R137) it was almost two
minutes, at 4:28. The boots cost the same earlier or later, so the other two did not move. We left the rest: our first kills come at 1:20, and less gold at the start would move the other two out of the match. League's times are from two gaming sites and from professional play, so they are not exact.

**What a part gives.** League's list says what a point of each stat costs there [5]. Our fights are smaller in numbers, and health and armor are worth more in them, so our parts give less for the same price.

| Part | Price | Gives | League's part |
|---|---:|---|---|
| Iron Spike | 350 | 3 AD | Long Sword 350 [5] |
| Glow Shard | 400 | 6 AP | Amplifying Tome 400 [5] |
| Heart Stone | 400 | 25 health | Ruby Crystal 400 [5] |
| Plate Scrap | 300 | 3 armor | Cloth Armor 300 [5] |
| Woven Charm | 400 | 4 magic resist | Null-Magic Mantle 400 [5] |
| Sandals | 300 | 0.2 m/s | Boots 300 [5] |
| Glass Bead | 600 | 10% crit | Cloak of Agility 600 [5] |
| Sand Glass | 250 | 2 haste | Glowing Mote 250 [5] |
| Quick String | 250 | 4% attack speed | Dagger 250 [5] |

| Middle part | Price | Made of | To put together | Gives |
|---|---:|---|---:|---|
| Leech Tooth | 900 | Iron Spike | 550 | 4% lifesteal, 5 AD |
| Fine Needle | 1,000 | 2 Iron Spike | 300 | 5 lethality, 7 AD |
| Stone Maul | 875 | Iron Spike | 525 | 8 AD |
| Great Heart | 900 | Heart Stone | 500 | 55 health |
| Ring Coat | 800 | Plate Scrap | 500 | 8 armor |
| Warded Cloak | 850 | Woven Charm | 450 | 10 magic resist |
| Sworn Hammer | 1,050 | 2 Iron Spike, Sand Glass | 100 | 7 AD, 3 haste |
| Red Axe | 1,100 | Iron Spike, Heart Stone | 350 | 6 AD, 35 health |
| Tall Candle | 850 | Glow Shard | 450 | 13 AP |
| Ash Page | 850 | Glow Shard, Sand Glass | 200 | 9 AP, 3 haste |
| Twin String | 700 | 2 Quick String | 200 | 12% attack speed |

The prices of the middle parts are League's **from memory** (Pickaxe, Giant's Belt, Phage and their like). They have not been looked up.

**At 10:00 parts alone are worth less than items, at 6:00 not always.** Wins in 100, three against three, 24,000 fights for each time, give or take 2, measured on 23 December 2026 with the boots first:

| | 6:00, our build | 6:00, best of the parts | 10:00, our build | 10:00, best of the parts |
|---|---:|---:|---:|---:|
| Iron Body | 51 | **56** | **68** | 51 |
| Killing Blow | 47 | **52** | **53** | 48 |
| Warrior | **54** | 48 | **53** | 50 |
| Vanguard | **58** | 47 | **61** | 46 |
| Hunter | **61** | 60 | **65** | 50 |
| Longbow | 49 | 49 | **68** | 44 |

"Best of the parts" is the best of two or three bags of middle parts. **Not solved:** at 6:00 both Jinwoos do better with nothing but Great Hearts than with their build, by 5. The
first full item has just come then, and these fights go on until one side is dead, so health counts most. At 10:00 it is over. Hunter with Twin Strings and Longbow with Stone Mauls are even with their builds at 6:00.

What the first test taught us: with League's stats for the price **health and armor were far too cheap** for our fights. One defensive item won 82 to 88 of 100 team fights for a Jinwoo, one damage
item 54. So a defensive item gives about a third less than it would in League.

## The boots

Made of Sandals and one or two parts. All give **0.4 m/s**. The prices are League's [5]; Berserker's, Ionian, Mercury's, Steelcaps.

| Boots | Price | Made of | Also | Buy them when |
|---|---:|---|---|---|
| **Iron Soles** | 1,200 | Sandals, Plate Scrap | 12 armor | They punch and shoot |
| **Still Soles** | 1,250 | Sandals, Woven Charm | 12 magic resist, stuns, roots and taunts are 20% shorter | A Vanguard waits for you, or they have a mage |
| **Quick Soles** | 1,100 | Sandals, 2 Quick String | 14% attack speed | You live from basics |
| **Clear Soles** | 900 | Sandals, Sand Glass | 8 haste | You live from abilities |

## The 20 items

Prices are those of League items of the same kind, 2,200 to 3,500 [5]. "To put together" is what is left when you have all parts. "Health of his" means the target's. Times in brackets are ticks at 30 a second.

| Item | Price | Parts | To put together | Stats | Passive | Buy it when | Their answer |
|---|---:|---|---:|---|---|---|---|
| **Fighter** | | | | | | | |
| **Grudgebearer** | 3,000 | Red Axe, 2 Iron Spike, Heart Stone | 800 | 14 AD, 100 health | *Grudge:* each hit on a hero gives **+2 AD, up to 5 times (+10)**, for 4 s (120) | You stay in the fight | Break off for four seconds |
| **Counterweight** | 3,100 | Sworn Hammer, Stone Maul, Iron Spike | 825 | 21 AD, 8 haste | *Answer:* block a hero's hit, and your next physical hit on a hero within 4 s (120) does **8% of his max health** more, physical | You block well. They have a tank | Do not hit into his guard |
| **Unfallen Sash** | 3,200 | Red Axe, Stone Maul, Heart Stone | 825 | 110 health, 15 AD | *Unfallen:* hurt below 35% health, you get a shield of **12% max health** for 3 s (90). Once a minute | They finish you with one burst | Hit him, wait out the shield, hit again |
| **Tank** | | | | | | | |
| **Nettle Mail** | 2,450 | Ring Coat, Plate Scrap, 2 Heart Stone | 550 | 17 armor, 65 health | *Sting:* whoever hits you with a basic takes **8 + 10% of your armor from items** magic damage and **heals 40% less** for 3 s (90). It never kills | They live from basics or lifesteal | Abilities. Giantfeller |
| **Hushcloak** | 2,900 | 2 Warded Cloak, Heart Stone | 800 | 25 magic resist, 105 health | *Hush:* the first ability of a hero that hits you does **40% less**. Again after 10 s (300) without one | One big ability kills you | Hit him with a small one first |
| **Slowheart** | 3,100 | 2 Great Heart, Heart Stone | 900 | 310 health | *Slow blood:* 5 s (150) without hitting a hero and without being hurt **by anything, camps and minions too** (R82), and you heal **2% max health a second** | You go in first, get out and go in again | Follow him. One arrow every five seconds is enough |
| **Oath Banner** | 2,200 | Ring Coat, Woven Charm, Sand Glass | 750 | 12 armor, 12 magic resist, 6 haste | *Oath:* you and friends within 6 m take **6% less** damage. Two banners do not add up | Your team fights together | Fight him alone |
| **Marksman** | | | | | | | |
| **Stormstring** | 3,000 | Twin String, Stone Maul, Quick String | 1175 | 18% attack speed, 10 AD | *Storm:* each basic on a hero gives **+4% attack speed, up to 5 times (+20%)**, for 3 s (90) | You can shoot for long | Jump on her. Nettle Mail |
| **Dead Eye** | 3,500 | 2 Stone Maul, Glass Bead | 1150 | 25% crit, 16 AD | *Dead Eye:* your crits do **230%** instead of 200% | Damage first | Block. Nobody sees a crit coming, so block the arrow that would kill you |
| **Red Thread** | 3,400 | Leech Tooth, 2 Stone Maul | 750 | 10% lifesteal, 21 AD | *Overflow:* healing over full becomes a shield, up to **10% max health**, for 5 s (150) | They poke you out of lane | Healing cut |
| **Giantfeller** | 3,300 | Fine Needle, Stone Maul, Iron Spike | 1075 | 20 AD, 25% armor penetration | *Giantfeller:* **1% more damage** for each 75 max health he has more than you, up to 8% | Two of them buy armor | Health does not help him much now. Kill him first |
| **Assassin** | | | | | | | |
| **Ambusher's Knife** | 2,800 | Fine Needle, 2 Iron Spike | 1100 | 11 lethality, 14 AD | *Ambush:* your first hit on a hero you have not hit for 8 s (240) does **30 + 20% of your AD** more | You come out of the brush | Armor. Stay together |
| **Nightstep Cloak** | 3,000 | Sworn Hammer, Stone Maul, Iron Spike | 725 | 22 AD, 10 haste | *Nightstep:* have a part in a kill, and your **E is ready** and you run 25% faster for 2 s (60) | You want the second one too | Do not stand alone beside a friend who is nearly dead |
| **Rustfang** | 2,800 | Red Axe, Stone Maul, Heart Stone | 425 | 17 AD, 95 health | *Rust:* your hits on heroes cut healing by **40%** for 3 s (90) | A Warrior, Red Thread, Mira | Win before healing matters |
| **Mage** | | | | | | | |
| **Cinderbook** | 3,000 | 2 Tall Candle, Glow Shard | 900 | 50 AP | *Cinders:* abilities burn a hero for **2% max health** over 2 s (60), magic | They have much health | Magic resist |
| **Hollow Star** | 3,000 | Tall Candle, 2 Glow Shard | 1350 | 34 AP, 30% magic penetration | None. The penetration is the point | Two of them buy magic resist | Health instead |
| **Frostglass** | 2,600 | Tall Candle, Glow Shard, Heart Stone | 950 | 30 AP, 85 health | *Frost:* abilities slow a hero by **20%** for 1 s (30) | They run at you | A dash |
| **Ash Veil** | 2,850 | Ash Page, Tall Candle, Glow Shard | 750 | 36 AP, 10 haste | *Ash:* abilities cut healing by **40%** for 3 s (90) | They heal | As with Rustfang |
| **Support** | | | | | | | |
| **Kind Lantern** | 2,200 | Ash Page, Glow Shard, Sand Glass | 700 | 25 AP, 6 haste | *Kindness:* your heals and shields are **20% stronger**, and whoever gets one runs 15% faster for 1.5 s (45) | You heal | Healing cut |
| **Pactstone** | 2,300 | Great Heart, Plate Scrap, Sand Glass | 850 | 75 health, 9 armor, 6 haste | *Pact:* **12% of the damage** your nearest friend within 8 m takes goes to you instead, before your own armor | One friend carries the match | Hit the one with the stone, he is softer than he looks |

**Two passives on one hit:** when the same hit has the answer of Counterweight **and** the ambush of Ambusher's Knife, both are used up and only the larger one pays, and the bonus of a good block (R117) does not multiply it. Otherwise
the two and two more items let one button kill a healthy Kite.

**What stacks:** the stats of all items. A passive counts once, whoever carries it twice in a team. Healing cuts do not add up.

**Which item answers what.** For everything somebody can build there is something to buy against it, for a fighter or carry and for a tank:

| They have | A damage hero buys | A tank buys |
|---|---|---|
| Armor | Giantfeller, Counterweight | - |
| Much health | Counterweight, Cinderbook, Giantfeller | - |
| Healing | Rustfang, Ash Veil | Nettle Mail |
| Basics that never stop | Counterweight | Nettle Mail, Iron Soles |
| One big burst | Unfallen Sash | Hushcloak, Oath Banner |
| Stuns, a taunt | Still Soles | Still Soles, and Iron Body with Mountain |
| Runners | Frostglass, Nightstep Cloak | - |

## What to buy: one key for each spec

**The boots come before the first full item** (R137), for people and bots alike. So the first item comes nearly when it does in League, and nobody pays more or less for it.

V buys the next step of this list. When the gold is not enough for the full item it buys the dearest step towards it that he can pay: a middle part, or a plain one. The first purchase, with the 500 of the start, is a plain part that the first full items of **both** specs need.

| Hero, spec | 1 | 2 | 3 | 4 | 5 | 6 | Swap |
|---|---|---|---|---|---|---|---|
| Jinwoo, Iron Body | Iron Soles | Unfallen Sash | Nettle Mail | Grudgebearer | Hushcloak | Slowheart | They have a mage: Hushcloak third |
| Jinwoo, Killing Blow | Clear Soles | Ambusher's Knife | Unfallen Sash | Nightstep Cloak | Giantfeller | Dead Eye | Two tanks: Giantfeller third |
| Braum, Warrior | Clear Soles | Unfallen Sash | Grudgebearer | Rustfang | Counterweight | Nettle Mail | They heal: Rustfang third |
| Braum, Vanguard | Iron Soles | Nettle Mail | Slowheart | Hushcloak | Oath Banner | Pactstone | They heal nothing and hit with abilities: Hushcloak second, right after the boots |
| Kite, Hunter | Quick Soles | Stormstring | Dead Eye | Red Thread | Giantfeller | Unfallen Sash | Two tanks: Giantfeller third |
| Kite, Longbow | Quick Soles | Dead Eye | Giantfeller | Stormstring | Red Thread | Unfallen Sash | Someone always jumps on her: Unfallen Sash third |
| Sable, Flood | Clear Soles | Cinderbook | Frostglass | Ash Veil | Hollow Star | Kind Lantern | |
| Sable, Lance | Clear Soles | Ash Veil | Hollow Star | Cinderbook | Frostglass | Unfallen Sash | |
| Vex, Hit and Run | Clear Soles | Nightstep Cloak | Ambusher's Knife | Giantfeller | Rustfang | Dead Eye | |
| Vex, Executioner | Clear Soles | Ambusher's Knife | Nightstep Cloak | Giantfeller | Unfallen Sash | Dead Eye | |
| Mira, Battlemage | Clear Soles | Cinderbook | Ash Veil | Hollow Star | Frostglass | Unfallen Sash | |
| Mira, Healer | Clear Soles | Kind Lantern | Oath Banner | Frostglass | Pactstone | Ash Veil | |

- **Killing Blow buys Unfallen Sash third, no longer Dead Eye.** His crit is a promise of the spec and not a roll of the dice, so crit chance gives him little. In fights at 10:00 that is worth 57 instead of 43, at 6:00 nothing.
- **The swap is suggested, never done alone.** The key shows what it will buy before you press it, and a small arrow when the list has moved because of what they have. Rules for the swap are plain counts: two of them with
  40 or more armor from items, or one with a healing item or a healing spec.
- Before 2:15 nobody has a spec. Until then the key buys only what is right for both: Jinwoo, Kite and Vex a **Spike**, Braum a **Heart**, Sable and Mira a **Shard**. Then Sandals. Both go into the build: the part into the first full item, the Sandals into the boots.
- This matters more than it looks: Riot says about 68% of League players find their way through the shop with the recommended items [4]. So for most people **the recommended build is the item system.**

## Bots

- They use the same orders as people: the one key, and with it the list of the left spec. They do not take the swaps yet.
- They go home for gold when they carry **75% or more of what the next item costs**, can pay a step towards it, no enemy hero is within 9 m and no enemy minion near, and they are not on a camp. They also buy whenever they are home or dead for another reason.
- Beginner bots go home only when they are hurt, and buy then.
- How they judge a fight must count armor. Today they add up damage only (`BotKit.DamageIn`). In our test they simply took 78% of it.

## What the shop window needs

1. **The strip in the HUD, always there:** gold, six slots, and beside them the next thing V buys, with its price. It fills up like a glass while the gold comes in. When you can afford it and are at home, it
   glows. When you can afford it and are not at home, a small house with a B appears.
2. **P opens the shop** over the middle of the screen; the match goes on and the hero still obeys the right mouse button beside it. Left: your list for this spec, in order. Middle: all 20 items by six roles, on one page
   without scrolling. Right: the item you point at, with **stats, passive, price now, and what it changes on you**: "attack damage 124, then 138".
3. Items that answer what they have carry a small mark and say why in five words: "two of them wear armor".
4. Buy with a double click, right click or by dragging to a slot. Sell from the slot. Undo is one big button while it works.
5. **A stat sheet** under the portrait: the 15 numbers. Point at one and it says what it does in one line. Stacks of an item or spec stand as small numbers above it.
6. **On the body:** a crit shows when it lands, never before. Boots and items are not drawn on the hero in the first version.
7. **Tab:** six slots for each hero. An enemy's with the time of the last look.

## What our simulation says

**Measured on 23 December 2026 after T-127,** with League's prices and gold, crits by chance and the boots before the first full item (R137). 960 whole matches each, give or take 3, with **gates that gain 12 armor a minute**
(today it is 3, see "Everything alive"). It replaces a table that had been played with old values of the specs:

| Gates with 12 armor a minute | Regular bots | Strong bots |
|---|---:|---:|
| Half are over by | 15:00 | 14:48 |
| End by the core, not by the clock | 49% | 58% |
| Ahead in gold at 8:00 wins | 59% | 60% |
| Ahead in gold at 10:00 wins | 64% | 67% |
| Takedowns a match | 11.8 | 10.1 |
| Killing Blow against Iron Body | **58 to 42** | **57 to 43** |
| Warrior against Vanguard | 52 to 48 | 55 to 45 |
| Hunter against Longbow | 50 to 50 | 49 to 51 |

- **Killing Blow is over our limit of 55** in whole matches, by 2 or 3. In fights to the end it is the other way round, see below.
- These matches knew only the plain numbers of items. With 12 armor a minute too many of them reached the clock. Measured again with everything alive, it is 3 now: see the next part.
- **In fights to the end the picture is the other way round:** at 10:00 Iron Body 58 to 42, Vanguard 56 to 44, Longbow 54 to 46. Both benches are right about a part of the game, so no spec was touched.
- **Q alone never kills a healthy hero:** with the recommended build and the largest bonus for a block it takes at most 74% of Kite at 6:00, 76% at 10:00 and 81% at 15:00. Without the bonus it is 63, 64 and 68%. `OneButtonTests` tries
  every set of four and five damage items. For that Red Thread has 21 AD and Giantfeller 20. With 24 and 21 one set of five killed Kite.
- These matches are of the bots before T-097. The new ones are more careful at gates.

### Everything alive: crits, passives, specs and pace (T-131)

The first measurement in which items do all they say, in the real match and with no throwaway code. **Played before the joins** with the bots who go for the Smith, the boots first (R137) and Mira, so the times
of items may shift a little: measure again when the balance is due. League's prices, 480 whole matches a column, Braum solo, Jinwoo jungle, Kite carry on both sides, specs and
upgrades by chance. Give or take 2 to 4.

| Armor of a gate, a minute | Bots | Half are over by | Reach 15:00 | Ended by the core | Ahead in gold at 8:00 wins | At 10:00 | Takedowns |
|---:|---|---:|---:|---:|---:|---:|---:|
| 0 | regular | 12:42 | 18% | 82% | 66% | 66% | 12.4 |
| | strong | 11:50 | 18% | 83% | 63% | 64% | 7.9 |
| **3, now** | **regular** | **13:44** | **30%** | **70%** | **64%** | **64%** | **13.4** |
| | **strong** | **12:27** | **22%** | **78%** | **64%** | **63%** | **8.5** |
| 6 | regular | 14:48 | 44% | 56% | 62% | 63% | 14.0 |
| | strong | 13:13 | 23% | 77% | 61% | 62% | 8.7 |
| 12 | regular | 15:00 | 66% | 34% | 63% | 64% | 14.7 |
| | strong | 14:04 | 35% | 65% | 59% | 64% | 9.2 |

- **Gates get 3 armor a minute** (`StatTable.GateArmorPerMinute`). The target is that half are over between 12:30 and 14:00 and at most 30% reach the clock (`PACE.md`). Only 3 does that, but for 3 seconds of the strong bots.
  Before that we proposed 6: attack speed, crits and passives end matches faster than we thought, but not that fast.
- **A lead is worth 64%** at 8:00, inside of the 60 to 75% that we want.

| Wins of 100, with 3 | Regular | Strong |
|---|---:|---:|
| Killing Blow against Iron Body | 53 to 47 | 53 to 47 |
| Warrior against Vanguard | 50 to 50 | 53 to 47 |
| Hunter against Longbow | 47 to 53 | **57 to 43** |

- **The specs are close now.** Before (T-127) Killing Blow won 62 and 66, Warrior 60 and 57. Only Hunter in the hands of strong bots is above our limit of 55. We left her: no fine tuning before the polish.

| Half of those who get it have it by, with 3 | First full item | Second | Third |
|---|---:|---:|---:|
| Regular | 5:03, all | 10:12, 92% | 12:38, 41% |
| Strong | 4:54, all | 10:03, 85% | 12:31, 26% |

**How a hit is worked out,** when a hero hits a hero. Always in this order, and every passive at most once:
1. Before the damage: first his spec, then his items. A crit multiplies the basic or the punch. What Ambush or Answer add comes after the crit.
2. A guard. If it stops the hit, a crit is spent, Answer is armed, and no other passive hears of the hit.
3. Pact takes its 12% away for the friend. Everything the attacker multiplies with counts for both parts, and then each meets the armor of whoever takes it.
4. One damage formula, with the armor that is left after the penetration of items **and** spec, less Hush and Oath. Shields first, then health. Unfallen helps at once, against the next hit of the same tick too.
5. After the hit: spec, items, then lifesteal and statuses.
6. After **all** hits of the tick, so that no order decides who lives: heals, then what Pact and Cinders do (they may kill), then stings (they never do).

What a passive does is no hit: it sets off nothing, is told to the screens as a passive (`SimEventFlags.Passive`), and neither gates nor minions come to help for it. Otherwise whoever stands under a gate in Nettle Mail and is hit
would have the gate on him.
Stacks count from the next tick on. Lifesteal works on heroes, minions, camps and gates, with the healing cut and without heal power. Pact and all other passives need heroes on both sides, but Oath helps against everybody, and crits hurt minions and camps.

**Everything below was measured with the first prices (800 and 200),** so read it for the comparison of items and builds, not for times.

Two benches, both throwaway code on a copy of T-092, Jinwoo's held block and quick dragon included. They show different things, and we believe neither alone.

- **Fights:** bots of three skill levels on open ground, one against one and three against three. No minions, walls, gates. They fight until one side is dead, so whoever lasts is favoured.
- **Whole matches:** the bots of T-066 with lanes, camps, gates, XP, shop trips, specs at 2:15 and upgrades at 6:15. Braum solo, Jinwoo jungle, Kite carry on both sides. They fight little, about 12 kills a match, and
  farm much, so whoever farms fast is favoured. We changed one thing in them: every archer now stands at most 6.5 m behind the front. Before, a Longbow stood so far
  back that it hardly ever shot at a gate (17 hits a match against Hunter's 54), and lost 77 of 100 for it. The ticket for the bots has to take that over.

### Whole matches: does the game still have its length, and what is a lead worth?

| | Half are over by | Reach 15:00 | The team with more gold at 8:00 wins |
|---|---:|---:|---:|
| Regular bots, today (300 matches) | 14:00 | 34% | 57% |
| **Regular bots, with stats, items and specs** (960) | **13:19** | **31%** | **60%** |
| The same without items, only levels and specs (160, an earlier round) | 15:00 | 68% | 54% |
| Strong bots, today (160) | 13:13 | not noted | 60% |
| **Strong bots, with all of it** (960) | **13:15** | **27%** | **60%** |

Give or take 3 for a share of wins with 960 matches, 6 to 8 with fewer.
- **Items end matches.** Without them two of three would run to the clock, because the gates get armor and nobody grows with them.
- **A lead is worth something, and not everything.** Regular bots who are ahead at 8:00 win 60%, today it is 57. At 10:00 it is 64%, and 63% among strong bots. The target is 60 to 75% at 8:00, so we are at its lower end. An
  earlier version with softer gates gave the team ahead 77% among strong bots. More armor on the gates (12 instead of 8 a minute) and T-092 brought it down; we did not test which of the two did more. Bots waste leads (T-061 saw it
  too), people waste fewer. So this is the first number to watch when you and your friends play.
- The target of `PACE.md`, 12:30 to 14:00, is met. If matches are too long, gates get less armor first.

### Buying in a match (T-123)

The real thing, no throwaway code: whole matches of bots with the shop, 240 for each line. Braum solo, Jinwoo jungle, Kite carry on both sides. Of the items only attack damage, health, armor, magic resist and
ability power count so far. Attack speed, haste, move speed, crits, passives and specs did not yet. **Measured again in "Everything alive" above.**

| Prices | Armor of a gate, a minute | Bots | Half are over by | Reach 15:00 | Ended by the core | More gold at 8:00 wins | At 10:00 |
|---|---:|---|---:|---:|---:|---:|---:|
| Ours, 200 and 800 | 12 | regular | 15:00 | 97% | 3% | 60% | 60% |
| | 12 | strong | 15:00 | 75% | 25% | 56% | 56% |
| Then | 0 | regular | 14:59 | 50% | 50% | 58% | 60% |
| Then | 0 | strong | 13:18 | 27% | 73% | 53% | 53% |
| League's (T-127, not in yet) | 12 | regular | 15:00 | 90% | 10% | 58% | 64% |
| | 12 | strong | 15:00 | 68% | 32% | 58% | 60% |
| | 6 | regular | 15:00 | 85% | 15% | 56% | 57% |
| | 6 | strong | 14:58 | 48% | 53% | 53% | 63% |
| | 3 | regular | 15:00 | 66% | 34% | 61% | 58% |
| | 3 | strong | 13:42 | 32% | 68% | 55% | 62% |
| | 0 | regular | 14:53 | 47% | 53% | 50% | 53% |
| | 0 | strong | 13:10 | 20% | 80% | 45% | 55% |

A match should end by the core and not by the clock. So 12 was too much for what items could do then, and the gates had none until T-131.
Trips home for gold are not the reason: without any, 90% and 70% reach 15:00 with 12 armor and League's prices.

| Half of those who get it have it by, with 0 armor | First full item | Second | Third |
|---|---:|---:|---:|
| Now, regular | 4:26, all | 11:04, 93% | 13:49, 26% |
| Now, strong | 4:08, all | 10:27, 92% | 13:32, 22% |
| League's prices, regular | 5:10, all | 10:55, 94% | 13:24, 32% |
| League's prices, strong | 5:03, all | 10:26, 84% | 12:57, 20% |

Boots are not counted. Now about 230 to 300 gold are left in a pocket at the end.

### One item at a time

Level 6, everybody has boots, one hero has one full item more. How often his team of three wins, 2,250 fights each, give or take 2. 50 would be "worth nothing".

| | Jinwoo | Braum | Kite | | Jinwoo | Braum | Kite |
|---|---:|---:|---:|---|---:|---:|---:|
| Grudgebearer | 64 | 56 | 74 | Stormstring | 55 | 54 | 78 |
| Counterweight | 58 | 53 | 70 | Dead Eye | 54 | 55 | 80 |
| Unfallen Sash | 73 | 62 | 72 | Red Thread | 56 | 54 | 73 |
| Nettle Mail | 76 | 68 | 64 | Giantfeller | 57 | 54 | 75 |
| Hushcloak | 63 | 53 | 51 | Ambusher's Knife | 63 | 59 | 80 |
| Slowheart | 73 | 60 | 61 | Nightstep Cloak | 55 | 56 | 72 |
| Oath Banner | 69 | 63 | 64 | Rustfang | 64 | 56 | 73 |

- **The roles come out by themselves:** Kite gains most from damage, the two who stand in front from defence.
- **Not yet right:** for Jinwoo and Braum a damage item is worth clearly less than a defensive one. These fights go on until everyone is dead and most of their damage is physical, and both help armor. We already cut the
  defensive items by a third and left the rest for real matches.
- Hushcloak is weak while there is no mage. That is meant so.
- **Never tested: the six items for mages and supports** (Cinderbook, Hollow Star, Frostglass, Ash Veil, Kind Lantern, Pactstone). Their heroes do not exist yet. Their numbers are League's prices and nothing more.

### Build against build, three against three at 10:00

How often a team wins that has this build. 12,000 fights, give or take 3.

| Jinwoo | | Braum | | Kite | |
|---|---:|---|---:|---|---:|
| Iron Body, recommended | 68 | Vanguard, recommended | 54 | Hunter, recommended | 57 |
| Iron Body, all tank | 65 | Vanguard, bruiser items | 58 | Hunter, lifesteal first | 47 |
| Iron Body, all damage | 44 | Warrior, recommended | 46 | Hunter, defence first | 43 |
| Killing Blow, recommended | 42 | Warrior, all tank | 52 | Longbow, recommended | 61 |
| Killing Blow, crit first | 36 | Warrior, all damage | 41 | Longbow, attack speed first | 57 |
| Killing Blow, against tanks | 45 | | | Longbow, against tanks | 35 |

In fights to the end more defence is nearly always a little better: see Vanguard and Warrior. We recommend the builds that make the spec what it says it is, and look again when people have played.

**Which build is right depends on who stands there.** Kite alone at 10:00, wins in 100 (900 fights, give or take 3):

| Kite buys | against Jinwoo's bruiser build | against Jinwoo's burst build | against another Kite with attack speed |
|---|---:|---:|---:|
| Attack speed | 11 | 47 | 50 |
| Defence first | 6 | **55** | **62** |
| Dead Eye and Giantfeller | **24** | **56** | 49 |
| All against tanks | 4 | 33 | 31 |

Buying *only* against armor is a mistake here, one Giantfeller is right. That is how it should be. In this table and in the one with single items nobody has a spec.

### Heads and kills are few

Six bots make about 12 kills in a match. Everything that needs kills (Nightstep Cloak, the hunt, Next!) will be worth more among people.


### Left out

| Idea | Why |
|---|---|
| Buying anywhere, as in Mobile Legends | Above |
| One huge item that everything else follows | League built that ("mythics") and took it out: too few heroes were served well [4] |
| Items that grow without end | A 14 minute match has no late game for them. Hunter has her heads, and they are capped |
| Actives such as a stasis or a blink | A block of our own is worth more than a button that makes you untouchable |
| Jungle and support items | Three players a team. The jungle pays about as much as the solo lane already |
| More gold for everyone | The other way to earlier items. It would undo what T-061 measured. Prices were easier to move |

## Tickets that follow

In this order. "Owns" names files that exist today, or folders the ticket makes. `Tests/**` means the tests beside the code. Each raises `RulesVersion` once.

**A. Armor, magic resist and a stat sheet for every hero**
- **User:** I can see what my hero is made of, and armor does what it does in League.
- **Lane:** serial, after T-092. The plain rules exist already (T-102, T-110). **Machine:** cloud. **Spec:** `STATS.md`
- **Owns:** new `Sim/Stats/**`, `Sim/Combat/**`, `Sim/World/HeroDef.cs`, `Sim/World/HeroState.cs`, `Sim/World/BasicAttackDef.cs`, `Sim/World/AbilityDef.cs`, `Sim/World/TickData.cs`, `Sim/World/Projectile.cs`, `Sim/World/FollowingShot.cs`, `Sim/Heroes/**`, `Sim/Casting/**`, `Tests/Relay.Sim.Tests/**` of these, `Tools/Relay.Tools/Matrix/**`
- **Done when:** each formula of the table has a test with its rounding · a hit carries its kind · hundredths of a tick add up over 100 attacks · crits by chance, and a blocked crit is spent · level 1 duels are within 5 points of the table in `STATS.md` · the matrix is clean

**B. XP and levels**
- **User:** I get stronger by being in my lane, and at level 3 my ultimate is there.
- **Lane:** serial, after A. **Machine:** cloud. **Spec:** `STATS.md`, R78, R81
- **Owns:** `Sim/Match/RankRules.cs` (becomes levels), new `Sim/Match/XpRules.cs`, `Sim/Loop/Stages/Economy/**`, `Sim/Lanes/LaneNumbers.cs`, `Sim/Camps/CampNumbers.cs`, `Sim/Loop/Stages/Lanes/**`, `Sim/Loop/Stages/Camps/**`, their tests
- **Done when:** shares for one, two and three heroes, both sides equal · level up while dead and in a cast · units grow each minute, unit against unit unchanged · the marks of a gate stay · first round of the jungle measured again

**C. Items as rules**
- **User:** none yet. Items work in the simulation. The plain rules are T-109.
- **Lane:** parallel to B in new files, serial for the hooks. **Machine:** cloud. **Spec:** this page
- **Owns:** new `Sim/Items/**`, `Content/Items/**`, `Tests/Relay.Sim.Tests/Items/**`. Hooks in `Sim/Combat/**` when B is merged
- **Done when:** one test for each passive, its end and its cap · no passive triggers another one · prices, slots, building, selling, undo · items for the three heroes that exist first, those of the mages with Sable

**D. The shop over the network**
- **User:** I press V at the fountain and own the item.
- **Lane:** serial, after C. **Machine:** cloud. **Spec:** this page, R92, `docs/MUST-HOLD.md` 1 and 2
- **Owns:** `Sim/World/Command.cs`, `Sim/Intake/**`, `Sim/Replay/**`, `Game/Packages/com.relay.protocol/**`, `Server/Relay.Server/**`, `Game/Packages/com.relay.client/**`, their tests
- **Done when:** buy, sell, undo as commands with a refusal that has a reason · replay and reconnect carry them · `HackerProbeTests`: no enemy gold, no items newer than the last look

**E. Two specs for each hero**: tickets B to E of `TREES.md`, after C, because they are written in stats.

**F. The shop window and the stat sheet**
- **User:** I see what I can buy, why, and what it changes.
- **Lane:** serial, after D, F of `TREES.md` and T-074. **Machine:** pc. **Spec:** "What the shop window needs"
- **Owns:** `Game/Assets/Relay/**`, `Tests/Unity/**`
- **Done when:** each of the seven points · Michael buys with one key without being told how

**G. Bots go shopping**
- **User:** Bots grow as I do.
- **Lane:** parallel to F, after D. **Machine:** cloud. **Spec:** "Bots"
- **Owns:** `Sim/Bots/**` (also: an archer stands at most 6.5 m behind the front, `Lanes.cs`), `Tests/Relay.Sim.Tests/Bots/**`, `Tools/Relay.Tools/Match/**`
- **Done when:** no bot dies with 1,000 gold in its pocket more than once in 20 matches · the match report shows levels, items and specs by minute

**H. Balance again**
- **User:** No build is always right.
- **Lane:** serial, after E and G. Takes the place of T-071. **Machine:** cloud. **Spec:** all three documents, `PACE.md`
- **Owns:** `docs/design/MATRIX.md`, `Tools/Relay.Tools/**`, numbers in `Sim/Heroes/**`, `Content/Items/**`
- **Done when:** the two benches of this page are commands of our own · half of the matches over between 12:30 and 14:00 · the team ahead at 8:00 wins 60 to 75% · no spec above 55% in whole matches, regular and strong bots · no item in more than 75% of the builds that win

T-102 and T-109 already build the plain rules of A and C, T-110 brings A to life. What they finish falls out of these tickets.

**Order:** T-092, A, then B and C, D, E, then F and G, H. The Smith (T-069) can go before or after, he needs only his 15%.

## Sources

Read on 23 December 2026. "Told by" means a news site or wiki, not the makers.

1. League wiki: https://wiki.leagueoflegends.com/en-us/Shop and https://wiki.leagueoflegends.com/en-us/Item
2. Told by ONE Esports, about the start of Wild Rift in 2020: https://www.oneesports.gg/wild-rift/wild-rift-will-have-a-different-item-system-than-league-of-legends/
3. Told by the Mobile Legends wiki: https://mobile-legends.fandom.com/wiki/Equipment
4. Riot, midseason and mythics: https://www.leagueoflegends.com/en-gb/news/dev/dev-midseason-and-mythics/
5. League wiki, what a point of each stat costs: https://wiki.leagueoflegends.com/en-us/Gold_efficiency
6. Riot, what items should do for each class (each with a clear use and a clear weakness): https://www.leagueoflegends.com/en-us/news/riot-games/preseason-2021-champion-class-item-goals/
7. Riot, how they judge an item, the 75% above is theirs for one hero and one mythic: https://www.leagueoflegends.com/en-us/news/dev/dev-updated-approach-to-item-balancing/
8. League wiki, gold: https://wiki.leagueoflegends.com/en-us/Gold
9. League wiki, minions: https://wiki.leagueoflegends.com/en-us/Minion
10. Told by lolnow.gg, after the wiki, for version 26.23
11. Told by boostingmarket, plates and the first turret
12. Told by guides-factory, after a video
13. Told by roamreport, about professional play
