# Items and the shop

What gold is for (T-095, 23 December 2026). The stats are explained in `STATS.md`, the specs in `TREES.md`.

## For Michael: two minutes

**Gold buys items, items give stats, and every full item has a passive that does something you can feel.** Structure from League, names and passives our own.

- **Where:** at your fountain, or while you are dead. B takes you home in 5 seconds, as built.
- **Slots:** 6, as in League: one for boots, five for items.
- **Prices are so simple that you never look them up:** a **part** costs **200** and gives one stat. **Boots** cost **400**. Every **full item** costs **800** and is made of two parts.
- **One key.** V buys the next thing of the build we recommend for your hero and spec. You never have to open the shop. Whoever wants to think opens it with P.
- You start with 200 gold: one part or simple boots.

**How fast it goes** (bots, 480 whole matches; half of them are over by 13:21):

| | First full item | Second | Third | Fourth |
|---|---|---|---|---|
| Half of those who get it have it by | 4:48 | 9:39 | 11:55 | 13:54 |
| How many get that far | all | 97% | 49% | 10% |

| What you own at | 6:00 | 10:00 | 14:00 |
|---|---|---|---|
| Solo lane | 0.9 items, half have boots | 1.2 and boots | 2.3 and boots |
| Jungle | 0.8, half have boots | 1.5 and boots | 2.5 and boots |
| Carry | 1.0, half have boots | 2.0 and boots | 3.3 and boots |

So nobody fills all six slots. **Your first item says who you are, the second is your answer to them, the third finishes the match.**
**Finishing an item is the moment you feel.** Parts alone are weak on purpose: whoever only collects parts loses.

**20 items and 4 boots.** The ones with a passive you will talk about:

| Item | Does |
|---|---|
| **Counterweight** | Block a hero's hit, and your next hit takes 8% of his whole health with it. The item for a good W |
| **Nettle Mail** | Whoever punches you is stung, and heals 40% less |
| **Dead Eye** | Every fourth hit is a crit, and it does 230% |
| **Nightstep Cloak** | Help to kill someone and your dash is ready at once |
| **Unfallen Sash** | Almost dead? A shield jumps up |

**What your wish costs, plainly:**
1. **A lead can snowball.** In our first version, among strong bots, the team ahead at 8:00 won 77 of 100. Now it is 60, and at 10:00 it is 63. That is about what we want, and close to today. What holds it: gates that get armor
   with time, your bounty (R88), and levels that come without last hits. People use a lead better than bots do, so we watch this one first.
2. **The first full item takes 5 minutes** of a match of 14. It is League's share of a match, but it is a wait. That is why parts cost only 200: the first one is there at 0:00, and there is something to buy on every trip.
3. **Shopping takes time:** about 20 seconds for a trip, most of a wave. That is a decision, and a good one: go home now, or stay and lose nothing.
4. **Work:** it is the biggest new system since the lanes, eight tickets, two of them begun. The list is at the end.

**Only your taste can answer these three** (all three documents together):
1. **Crits that you see coming** instead of luck: every fourth hit glows before it lands. Do you like that, or do you want League's dice?
2. **The names of the specs:** Iron Body and **Killing Blow**, Vanguard and **Warrior**, **Hunter** and **Longbow**. Is "Killing Blow" the right word for the glass cannon?
3. **How deep the shop goes:** is "every item 800, every part 200" pleasantly simple, or too simple for you?

---

## The shop

| Rule | Ours | Where it comes from |
|---|---|---|
| Where | Middle of the hero within 4 m of the middle of his fountain, or dead. Looking is possible everywhere | League: near the shop [1]. Wild Rift: only in the fountain [2]. Mobile Legends lets you buy anywhere [3] |
| Why not anywhere | Going home is the only moment in which a lane is open, and the reason why B exists. Without it, gold becomes stats in the middle of a fight | |
| Start | 200 gold on the clock at 0:00, passive gold from 0:10 as before | |
| Slots | 1 for boots, 5 for items. A part takes a slot until it is built in. Two boots are not possible, nor the same full item twice. Parts can be bought twice | League's six |
| Building | A full item costs 800 minus 200 for each of its parts that you own. They leave your slots. So the order of the parts is free | One step instead of League's two or three. Our bots shop eight or nine times a match, deaths included, and four or five of these finish something |
| Selling | 70% of the price, rounded down | League [1] |
| Undo | Takes back purchases and sales in reverse order, at full price, until you leave the fountain, return to life, are hurt, attack or cast. What you buy while a blow or a cast of yours runs counts for it and stays bought. Health never comes back twice (`STATS.md`, "When max health changes") | League [1] |
| Buttons on items | **None.** Every item is passive | Four abilities, a recall and a claim are enough. Wild Rift allows one [2]. In League, items with buttons "warp" how a hero is played, and Riot took some out again [4] |
| Potions, wards | None in the first version | We have no wards at all, and camps, levels and the fountain are the healing |
| Mistakes | A purchase that does not work says why: not at home, too little gold, slots full, you have it already | |

**Who sees what.** Your gold is seen by you and your team, as gold is today by its owner (R92). Items are shown in Tab: your team's always, an enemy's **as they were when your team last saw him**. As in
League. So a purchase betrays nothing, and nobody has to guess for long.

**The bounty** (R88) counts gold earned, never gold spent.

## Gold and prices

**Income does not change** (R78 to R88): last hits, half pay, camps, pieces of gates, bounties. What our regular bots earn in a whole match with items:

| Gold earned by | 3:00 | 6:00 | 10:00 | 14:00 | A minute |
|---|---:|---:|---:|---:|---:|
| Solo lane (Braum) | 500 | 1,050 | 1,790 | 2,520 | 180 |
| Jungle (Jinwoo) | 520 | 1,100 | 1,910 | 2,700 | 190 |
| Carry (Kite) | 640 | 1,340 | 2,350 | 3,360 | 240 |
| A player who gets every last hit, on paper | 780 | 1,590 | 2,670 | 3,750 | 270 |

**How we found the price.** In League a first full item of about 3,000 gold comes when roughly a third of the match is over. We want the same moment. At about 200 gold a minute that is 800. League's price
list then says what a point of each stat should cost [5]; ours is that list times 0.57, then moved by what our fights showed.

| Part, 200 gold | Gives | | Part, 200 gold | Gives |
|---|---|---|---|---|
| Iron Spike | 6 AD | | Glass Bead | 8% crit |
| Glow Shard | 11 AP | | Sand Glass | 5 haste |
| Heart Stone | 45 health | | Leech Tooth | 4% lifesteal |
| Plate Scrap | 7 armor | | Fine Needle | 8 lethality |
| Woven Charm | 7 magic resist | | Quick String | 8% attack speed |
| Sandals | 0.2 m/s | | | |

**A full item is worth about 550 to 650 gold in stats, and the passive is the rest. Two parts together are worth only 190 to 270.** So finishing an item is the jump, and a bag full of parts is a mistake. In the first version parts
paid their full price in stats, and then five of them beat a real item at 6:00. Now parts alone lose with every spec, clearly with five of the six. Three against three, wins in 100, 24,000 fights for each time, give or take 2:

| | 6:00, our build | 6:00, best of the parts | 10:00, our build | 10:00, best of the parts |
|---|---:|---:|---:|---:|
| Iron Body | **62** | 55 | **72** | 52 |
| Killing Blow | **46** | 44 | **47** | 45 |
| Warrior | **55** | 50 | **59** | 47 |
| Vanguard | **61** | 47 | **65** | 47 |
| Hunter | **56** | 49 | **73** | 40 |
| Longbow | **58** | 46 | **73** | 38 |

"Best of the parts" is the best of two or three bags for that spec: only hearts, only spikes, or the parts that suit it. **Killing Blow is close:** with nothing but hearts he is only 1 to 3 points behind our build, about as
much as the error of the test. He has the least health, so a heart helps him most. The Warrior with nothing but hearts is next. Health is the stat that is always right, so its part is the weakest.

What the first test taught us: with League's prices as they are, **health and armor were far too cheap** for our fights. One defensive item won 82 to 88 of 100 team fights for a Jinwoo, one damage
item 54. So a defensive item now gives about a third less than it would in League.

## The boots

400 gold, made of Sandals and 200 more. All give **0.4 m/s**.

| Boots | Also | Buy them when |
|---|---|---|
| **Iron Soles** | 12 armor | They punch and shoot |
| **Still Soles** | 12 magic resist, stuns, roots and taunts are 20% shorter | A Vanguard waits for you, or they have a mage |
| **Quick Soles** | 14% attack speed | You live from basics |
| **Clear Soles** | 8 haste | You live from abilities |

## The 20 items

All cost 800. "Health of his" means the target's. Times in brackets are ticks at 30 a second.

| Item | Parts | Stats | Passive | Buy it when | Their answer |
|---|---|---|---|---|---|
| **Fighter** | | | | | |
| **Grudgebearer** | Spike, Heart | 14 AD, 100 health | *Grudge:* each hit on a hero gives **+2 AD, up to 5 times (+10)**, for 4 s (120) | You stay in the fight | Break off for four seconds |
| **Counterweight** | Spike, Sand | 20 AD, 8 haste | *Answer:* block a hero's hit, and your next physical hit on a hero within 4 s (120) does **8% of his max health** more, physical | You block well. They have a tank | Do not hit into his guard |
| **Unfallen Sash** | Heart, Spike | 100 health, 14 AD | *Unfallen:* hurt below 35% health, you get a shield of **12% max health** for 3 s (90). Once a minute | They finish you with one burst | Hit him, wait out the shield, hit again |
| **Tank** | | | | | |
| **Nettle Mail** | Plate, Heart | 20 armor, 80 health | *Sting:* whoever hits you with a basic takes **8 + 10% of your armor from items** magic damage and **heals 40% less** for 3 s (90). It never kills | They live from basics or lifesteal | Abilities. Giantfeller |
| **Hushcloak** | Charm, Heart | 26 magic resist, 110 health | *Hush:* the first ability of a hero that hits you does **40% less**. Again after 10 s (300) without one | One big ability kills you | Hit him with a small one first |
| **Slowheart** | Heart, Heart | 300 health | *Slow blood:* 5 s (150) without hitting a hero and without being hurt **by anything, camps and minions too** (R82), and you heal **2% max health a second** | You go in first, get out and go in again | Follow him. One arrow every five seconds is enough |
| **Oath Banner** | Plate, Charm | 16 armor, 16 magic resist, 8 haste | *Oath:* you and friends within 6 m take **6% less** damage. Two banners do not add up | Your team fights together | Fight him alone |
| **Marksman** | | | | | |
| **Stormstring** | String, Spike | 18% attack speed, 10 AD | *Storm:* each basic on a hero gives **+4% attack speed, up to 5 times (+20%)**, for 3 s (90) | You can shoot for long | Jump on her. Nettle Mail |
| **Dead Eye** | Bead, Spike | 25% crit, 12 AD | *Dead Eye:* your crits do **230%** instead of 200% | Damage first | See the glow and block it |
| **Red Thread** | Leech, Spike | 10% lifesteal, 20 AD | *Overflow:* healing over full becomes a shield, up to **10% max health**, for 5 s (150) | They poke you out of lane | Healing cut |
| **Giantfeller** | Spike, Needle | 18 AD, 25% armor penetration | *Giantfeller:* **1% more damage** for each 75 max health he has more than you, up to 8% | Two of them buy armor | Health does not help him much now. Kill him first |
| **Assassin** | | | | | |
| **Ambusher's Knife** | Needle, Spike | 12 lethality, 15 AD | *Ambush:* your first hit on a hero you have not hit for 8 s (240) does **30 + 20% of your AD** more | You come out of the brush | Armor. Stay together |
| **Nightstep Cloak** | Spike, Sand | 22 AD, 10 haste | *Nightstep:* have a part in a kill, and your **E is ready** and you run 25% faster for 2 s (60) | You want the second one too | Do not stand alone beside a friend who is nearly dead |
| **Rustfang** | Spike, Heart | 18 AD, 100 health | *Rust:* your hits on heroes cut healing by **40%** for 3 s (90) | A Warrior, Red Thread, Mira | Win before healing matters |
| **Mage** | | | | | |
| **Cinderbook** | Shard, Shard | 50 AP | *Cinders:* abilities burn a hero for **2% max health** over 2 s (60), magic | They have much health | Magic resist |
| **Hollow Star** | Shard, Shard | 34 AP, 30% magic penetration | None. The penetration is the point | Two of them buy magic resist | Health instead |
| **Frostglass** | Shard, Heart | 34 AP, 100 health | *Frost:* abilities slow a hero by **20%** for 1 s (30) | They run at you | A dash |
| **Ash Veil** | Shard, Sand | 38 AP, 10 haste | *Ash:* abilities cut healing by **40%** for 3 s (90) | They heal | As with Rustfang |
| **Support** | | | | | |
| **Kind Lantern** | Shard, Sand | 34 AP, 8 haste | *Kindness:* your heals and shields are **20% stronger**, and whoever gets one runs 15% faster for 1.5 s (45) | You heal | Healing cut |
| **Pactstone** | Heart, Plate | 100 health, 12 armor, 8 haste | *Pact:* **12% of the damage** your nearest friend within 8 m takes goes to you instead, before your own armor | One friend carries the match | Hit the one with the stone, he is softer than he looks |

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

V buys the next step of this list. When the gold is not enough for the full item it buys its parts. The first purchase, 200 gold at the start, is a part that the first items of **both** specs need.

| Hero, spec | 1 | 2 | 3 | 4 | 5 | 6 | Swap |
|---|---|---|---|---|---|---|---|
| Jinwoo, Iron Body | Unfallen Sash | Iron Soles | Nettle Mail | Grudgebearer | Hushcloak | Slowheart | They have a mage: Hushcloak third |
| Jinwoo, Killing Blow | Ambusher's Knife | Clear Soles | Dead Eye | Nightstep Cloak | Giantfeller | Unfallen Sash | Two tanks: Giantfeller third |
| Braum, Warrior | Unfallen Sash | Clear Soles | Grudgebearer | Rustfang | Counterweight | Nettle Mail | They heal: Rustfang third |
| Braum, Vanguard | Nettle Mail | Iron Soles | Slowheart | Hushcloak | Oath Banner | Pactstone | They heal nothing and hit with abilities: Hushcloak first |
| Kite, Hunter | Stormstring | Quick Soles | Dead Eye | Red Thread | Giantfeller | Unfallen Sash | Two tanks: Giantfeller third |
| Kite, Longbow | Dead Eye | Quick Soles | Giantfeller | Stormstring | Red Thread | Unfallen Sash | Someone always jumps on her: Unfallen Sash third |
| Sable, Flood | Cinderbook | Clear Soles | Frostglass | Ash Veil | Hollow Star | Kind Lantern | |
| Sable, Lance | Ash Veil | Clear Soles | Hollow Star | Cinderbook | Frostglass | Unfallen Sash | |
| Vex, Hit and Run | Nightstep Cloak | Clear Soles | Ambusher's Knife | Giantfeller | Rustfang | Dead Eye | |
| Vex, Executioner | Ambusher's Knife | Clear Soles | Nightstep Cloak | Giantfeller | Unfallen Sash | Dead Eye | |
| Mira, Battlemage | Cinderbook | Clear Soles | Ash Veil | Hollow Star | Frostglass | Unfallen Sash | |
| Mira, Healer | Kind Lantern | Clear Soles | Oath Banner | Frostglass | Pactstone | Ash Veil | |

- **The swap is suggested, never done alone.** The key shows what it will buy before you press it, and a small arrow when the list has moved because of what they have. Rules for the swap are plain counts: two of them with
  40 or more armor from items, or one with a healing item or a healing spec.
- Before 2:15 nobody has a spec. Until then the key buys only what is right for both: Jinwoo, Kite and Vex a **Spike**, Braum a **Heart**, Sable and Mira a **Shard**. Then Sandals.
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
6. **On the body:** crit glow on fist or arrow. Boots and items are not drawn on the hero in the first version.
7. **Tab:** six slots for each hero. An enemy's with the time of the last look.

## What our simulation says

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
ability power count so far. **Attack speed, haste, move speed (T-112), crits, passives and specs (T-130) do not, so this is measured again when they do.**

| Prices | Armor of a gate, a minute | Bots | Half are over by | Reach 15:00 | Ended by the core | More gold at 8:00 wins | At 10:00 |
|---|---:|---|---:|---:|---:|---:|---:|
| Ours, 200 and 800 | 12 | regular | 15:00 | 97% | 3% | 60% | 60% |
| | 12 | strong | 15:00 | 75% | 25% | 56% | 56% |
| **Now** | **0** | regular | 14:59 | 50% | 50% | 58% | 60% |
| **Now** | **0** | strong | 13:18 | 27% | 73% | 53% | 53% |
| League's (T-127, not in yet) | 12 | regular | 15:00 | 90% | 10% | 58% | 64% |
| | 12 | strong | 15:00 | 68% | 32% | 58% | 60% |
| | 6 | regular | 15:00 | 85% | 15% | 56% | 57% |
| | 6 | strong | 14:58 | 48% | 53% | 53% | 63% |
| | 3 | regular | 15:00 | 66% | 34% | 61% | 58% |
| | 3 | strong | 13:42 | 32% | 68% | 55% | 62% |
| | 0 | regular | 14:53 | 47% | 53% | 50% | 53% |
| | 0 | strong | 13:10 | 20% | 80% | 45% | 55% |

A match should end by the core and not by the clock. So 12 is too much for what items can do today: the gates stay at 0, and 12 waits beside it (`StatTable.GateArmorWithItems`).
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
| Two or three steps of parts | Too few trips for it (see "Building") |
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
- **Done when:** each formula of the table has a test with its rounding · a hit carries its kind · hundredths of a tick add up over 100 attacks · the crit meter, and a blocked crit is spent · level 1 duels are within 5 points of the table in `STATS.md` · the matrix is clean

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
