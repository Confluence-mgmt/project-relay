# Pace: gold, death, jungle and the Smith

Answers point 1 of `docs/VISION.md` (T-061, 22 December 2026). Numbers here replace the BUILD numbers of `SPEC.md` 07 to 10.

## For Michael: half a page

We read what League, Dota and five other games changed over the years, and why, and then played our own rules in thousands of matches between simple bots. Three things were wrong with ours:

- **Death was too cheap.** You were back at your gate after 11 to 18 seconds, and a lone killer had not scratched it. Nearly every bot match ran to the clock at 15:00.
- **Nothing helped the team behind**, and a gate paid nothing at all.
- **The jungle was a chore**, without risk. The Smith gave one ram, so ignoring him was fine.

What a player will notice:

1. **Dying costs more:** 8 seconds at the start, 25 at the end. One kill alone still does not take a gate. For that you need a friend or a second wave.
2. **Bounties as in League**, same math, cut to our gold. Run away with the match and you are worth up to 400 instead of 120, but only while your team is clearly ahead. Whoever keeps dying is worth less and less.
3. **Gates break in four pieces, and each piece pays.** A small push is a small win.
4. **Ranks get dearer**, so gold still means something in the last minutes.
5. **Camps hold like in League.** You stay nearly on top of the beast or it walks home and heals. A careless jungler ends his first round at half health.
6. **Block a camp and it breaks.** A perfect block brings it to its knees: 2 seconds, double damage. Whoever wants to rob you waits until your block is spent.
7. **The Smith gives you his own trick.** Whoever claims him carries the **Forged Guard** for 60 seconds: your perfect blocks throw the blow back at the enemy, as his do. He also sends one ram the first time, two the second, then three, then four.

Points 6 and 7 are ours. The rest is borrowed. With the new rules half of the bot matches are over by 14 minutes, and about 28 in 100 reach the clock instead of 93. One warning: whoever claims the last Smith wins about 7 in 10 bot matches. That may be too much, and we watch it. Bots are not people: the first real matches decide.

## What our own simulation says

Throwaway bots on the real rules (T-051 to T-054 and T-060): last hits, fights when stronger, ganks, camps, pushing with more people alive. They see through fog, all play Jinwoo, and the Smith was only "stand there alone for 2 s, get the rams". **700 matches a row.** Behind the +- is the 95% range that chance alone allows.

| Rules | Half are over by | Reach 15:00 | First gate falls | Gold lead at 8:00 | Last claimer of the Smith wins |
|---|---:|---:|---:|---:|---:|
| Today | 15.0 min | 93% +- 2 | 13.2 min | 363 +- 21 | 52% +- 4 |
| Today, only gate HP 2,400 | 15.0 | 82 +- 3 | 12.8 | 364 +- 21 | 52 +- 4 |
| Today, only the new death times | 15.0 | 71 +- 3 | 12.7 | 366 +- 21 | 55 +- 4 |
| **New, all together** | **14.0** (13.7 to 14.1) | **30 +- 3** | **10.2** | **324 +- 19** | **72 +- 3** |
| The same with other seeds | 14.0 (13.7 to 14.1) | 26 +- 3 | 10.5 | 304 +- 17 | 68 +- 3 |
| New, but gates at 3,000 HP | 14.6 | 41 +- 4 | 11.4 | 314 +- 18 | 72 +- 3 |
| New, but today's death times | 14.9 | 47 +- 4 | 11.7 | 304 +- 17 | 68 +- 3 |
| New, but always one ram | 14.9 | 44 +- 4 | 11.8 | 316 +- 18 | 52 +- 4 |
| New, but rams 1, 1, 2, 3 | 14.5 | 37 +- 4 | 11.6 | 316 +- 18 | 65 +- 4 |
| New, without bounties | 14.0 | 26 +- 3 | 10.5 | 419 +- 23 | 69 +- 3 |
| New, without gold for gates | 14.0 | 29 +- 3 | 10.7 | 298 +- 17 | 70 +- 3 |
| New, but today's ranks | 14.1 | 33 +- 3 | 10.3 | 330 +- 20 | 71 +- 3 |

- **Three things shorten a match: death times, more rams, weaker gates.** Bounties, gate gold and ranks do not change the length measurably.
- **Bounties shrink the lead** at 8:00 by about a quarter. One kill in five pays a shutdown. Gate gold and dearer ranks do not change the lead measurably. We keep them for how they feel: a small push pays, and gold counts longer.
- **The Smith decides more than twelve minutes of play.** The team ahead at 5:00 wins 50% +- 4, the last claimer about 70%, even when he was behind in gold (68 to 72%). With one ram it is 52 to 57%, so it is mostly the rams: four that nobody stops do about 3,900 damage. Bots defend badly against rams, people may not. We keep 1, 2, 3, 4, and T-071 decides.
- **It cannot tell** whether a lead is strong enough: the team ahead wins about half under every rule set, because bots waste leads.
- An earlier version of this page showed 13.3 min and 16% from 120 matches, and times at which bots reached rank 6. The first was too few matches and bots that favoured one side at the Smith, the second was my mistake. This table replaces it.

| Measured | Today | New |
|---|---|---|
| Dead, then back at the own gate, death at 2:00 / 6:00 / 12:00 | 11 / 14 / 18 s | 16 / 21 / 29 s |
| What one killer alone gets off the gate meanwhile | 0 / 0 / 0 HP | 0 / 0 / 100 HP, at best 480 (at 9:00) |
| Fountain to the middle of a lane / to the pit | 13 s / 12 s | the same |
| Lone laner, last hits only, enemy does the same | 2,810 gold at 15:00, rank 6 at about 13:15 | 3,500, rank 6 at about 13:10 |
| Same laner on paper, every last hit (4.5 gold/s) | rank 6 at 9:14 | rank 6 at 11:14 |
| Matches in which any bot reaches rank 6 | 97% | 41% |
| Jinwoo's first round, tells included: stands still | 73 s, 98% HP left | 71 s, 54%, dead at the end of round two |
| He only steps out of bites and slams | - | 71 s, 82% |
| He blocks when he can / and steps out too | - | 64 s, 90% / 67 s, 95% |
| Braum: stands / steps out / blocks / both | 64 s, 100% | 79 s, 61% / 81 s, 85% / 77 s, 90% / 78 s, 95% |
| The same from the real code (T-068), stands / moves / blocks / both. Jinwoo | - | 71 s, 54% / 73 s, 78% / 64 s, 90% / 66 s, 96% |
| Jinwoo with the boxer's block (T-092), the same four | - | 71 s, 54% / 73 s, 78% / 64 s, 90% / 66 s, 96%: nothing changes. The arms are up for 2.5 s, a camp comes down at the first parry and gets up after them |
| Braum | - | 77 s, 64% / 79 s, 80% / 68 s, 94% / 68 s, 98% |
| Kite, with his Q | - | dead in the third camp / 84 s, 96% / 82 s, 39% / 85 s, 91% |
| Kite circles its home at 3.8 m between shots, no W: HP left after Fang / Shell / Ember | - | A click every tick: 100 / 100 / 96%, 84.2 s. Every 6 ticks: 100 / 100 / 81%, 94.0 s |
| Jinwoo steps in and out of the ring | - | never kills a camp, it resets 21 to 31 times in 90 s |
| Kite, basics only, always in the ring: Fang / Shell / Ember | - | 27 / 30 / 34 s. Standing still costs 53 / 55 / 66% HP. The same circling: 100 / 100 / 91% left after 108 s, every 6 ticks 100 / 100 / 76% after 122 s |
| Two equal Jinwoos trade blows, one is 3 ranks ahead | wins with 7% HP left | wins with 14% left |

**Why Kite loses more when he only blocks than when he moves:** his guard comes back after 11 s and stops one attack, a camp attacks every 2 to 3 s, and one who stands still takes all the others.

**An archer who circles well clears the jungle nearly unhurt.** That is accepted (R99): it takes him 11 to 21 s longer than Jinwoo, and constant clicking. Fang may get
one bite in, and the rest of what he loses goes to Ember's bolts.

**What stepping out costs:** done perfectly, almost no time: Jinwoo 0 s at Fang and 0.5 s at Shell, Braum 0.8 and 2.0 s, because it fits between two punches. The price is attention:
0.8 m in the 0.5 s of the tell, every 2 s, and one miss is 40 HP. Blocking is faster, because of the break.

## What the others do, and why

LoL numbers are from patch 26.1 (January 2026) unless dated. Later patches were checked only for the bounty.

| Topic | What they do | Why, in their words or numbers | What happened |
|---|---|---|---|
| Comebacks | LoL: shutdowns, objective bounties, extra XP for those behind | The way back should be hard but real, and earned by a mistake of the leaders, never given [1] | Changed again in 2019, 2022, 2024 and 2025 [1][3][4][8] |
| Bounties | LoL 25.09 (2025): extra gold only on a member of the team that is ahead [2][3] | In close games one shutdown threw either team far ahead [3] | Before that, 2019: farm counts too, because farm is a lead that no kill ever shows [4] |
| Too much help | Dota 6.82 (2014): big gold for the team behind | - | One fight could turn a match. Cut to about a quarter within days [5][6] |
| Weak victims | LoL Swiftplay, LoL 14.21: whoever keeps dying is worth less [7][8] | Hunting the weakest player should not pay [7] | - |
| Gates | LoL: plates in every tower that stay all match, 120 gold each on the outer one [9][10] | Small steady rewards for pushing [9] | 2019: plates made leads snowball, so bounties and later nerfs had to follow [4][11] |
| Death time | LoL 10 s at level 1 to 52.5 s at 18, up to half more late [12]. ARAM about 11 to 40 s [12]. Swiftplay 10 to 40 s, from 25:00 on up to half more [10]. Dota 12 to 100 s [13] | LoL 2024: 4 s more at levels 1 to 8, because early deaths meant little [14]. Heroes 2015: 9 to 15 s at level 1, same reason [15] | Swiftplay feared that short timers stall the end, and added stronger waves [10] |
| Dead time | LoL: faster walk back to the lane [10] | Less time without a decision | - |
| Income | Dota 7.42: passive gold flat at 90 a minute, no longer rising [16]. Swiftplay: a share for a missed last hit nearby [7] | - | - |
| Wave clock | LoL: first wave at 0:30, waves every 30, 25, then 20 s [9][10] | Into the action sooner, more chances to end [9] | We already have 0:00 and 25 s |
| Jungle risk | LoL 2023: less healing, slower first round [17] | Slower first rounds make early raids harder, because being raided felt miserable [17] | They cut healing less than they now want [17] |
| Leash | LoL 2023: most rings cut from 800 to 1,000 units to 650 [33], then loosened a little [17] | Edges felt like a slap to new players [18] | Too tight took the mastery out [17] |
| Jungle lead | LoL 2021: camps return after 2:15 instead of 2:00, extra XP for a jungler behind [19] | One role decided too many matches [19] | - |
| Timers | LoL 25.17 (2025): full timers from one look at an empty camp | - | Too much. Riot announced a big cut for the next patch [20] |
| How many bosses | LoL 2026: Atakhan and Feats removed, most epic monsters give less gold and are tougher, but a drake's kill gold rose from 25 to 75 [9][10] | Too many things at once. Losing teams need time to contest [9] | - |
| What a boss gives | Baron: buff and strong waves. In Swiftplay it survives death [10]. Wild Rift: attack buff, stronger wave and a siege machine [21] | Tools to end a match | - |
| Growing boss | Dota: Roshan is stronger each minute, and later kills drop more [22] | - | - |
| Boss at the end | Pokemon Unite: Zapdos shut the goals of the losers, Rayquaza strengthens the winners instead [23] | The maker calls it more of a buff than a debuff | Its reviewer had called the old one a coin flip [23] |
| All in the middle | Deadlock, May 2026: urn and boss both in mid | - | Everyone met in mid and the winner took both. Undone within days [24] |
| Short matches | Unite 10 min fixed [25], Battlerite 5 to 8 min [26], Heroes about 15 to 20 min [27] | A fixed end is easier to learn [25] | Nexus Blitz put events nearer to the leaders by accident, and fixed it [28] |

**The five reasons we take over:** a death must cost something from the first minute. Running away with a match makes you worth hunting. Help for the losing team is earned in a fight, and small. Rewards come in small pieces. One big thing on the map at a time, and it ends the match.

## The rules, for builders

Time in ticks at 30 a second, whole numbers, floors as in SPEC 32.

### Gold: borrow and simplify

**The amounts of gold here are replaced by R124** (23 December): everything pays League's amount times 2.5, see `ITEMS.md`, "Gold and prices". The rules, ratios and times below still hold.

| Rule | Today | New | Kind |
|---|---|---|---|
| Passive, last hits, camps (80) | 1/s, 16, 20, 32 | the same | keep |
| Missed last hit | nothing | An enemy minion that dies to anything but a hero pays **half (8 / 10 / 16)** to the nearest living hero of the other team within 10 m, ties to the lowest seat, only if his team sees it die (R94). Never twice for one minion | borrow, change |
| Hero kill, assists | 120, 40 | 120, half the payout for helpers (60 at most), and the bounty below | copy League |
| Gate pieces | 0 | At 75, 50 and 25% HP: **60 gold**, split among living enemies of the gate within 12 m of its middle, rest to the lowest seat. If nobody is there, nobody is paid. When it falls: **60 to each** of the three, dead or alive. One hit through several marks pays all of them | borrow, change |
| Boss, core | 0 | 0 | keep |

Half pay means that a beginner who misses still grows, while a second hero in a lane adds nothing, so early 2v1s are not fed.

### Bounty: League's system (T-076)

**The amounts of gold here are replaced by R124** (23 December): everything pays League's amount times 2.5, see `ITEMS.md`, "Gold and prices". The rules, ratios and times below still hold.

League 14.21 with its changes up to 26.3 [8][3][29][30][31]. **Gold amounts x 0.4** (their whole kill is 300, ours 120), ratios unchanged. Their 6:00 becomes 3:00, because our match is half as long. Each hero has one signed number `b`, from 0, never below -100. Keep it in 1/420 gold, so every ratio is whole. Floor only to pay or show.

| Part | League | Ours |
|---|---|---|
| Whole kill | 300, from level 7 on up to 420 | **120**. We have no XP levels, so it does not grow |
| `b` grows | 1 per 3 gold from kills and assists, 1 per 20 from minions and monsters. While `b` < 0: 1 per 5 and 1 per 7 | the same, camps and half pay count |
| Never counts | Towers, passive. Shutdown gold unless your own `b` < 0 | the same, so no gate pieces |
| Kill pays | 300 + shutdown. If `b` < 0: 300 + b, at least 50 | **120 + shutdown. If `b` < 0: 120 + b, at least 20** |
| Shutdown | what `b` has above 100, at most 700, the rest stays for the next life | **above 40, at most 280** |
| Helpers | half the payout, at most half a whole kill, in equal parts | the same: **at most 60**, rest to the lowest seat |
| After the death | shutdown gone. Without one, `b` falls 1 per 3.5 gold given out | `b` > 40: max(0, b - 320). Otherwise the same as League |
| When gains count | 5 s after the last fight with an enemy hero | the same. A death uses the old `b` |
| Switched off | from 6:00, unless the team is clearly ahead: shutdown cut by 100, 90, 60, 30, 0% | **from 3:00**. Team gold lead under 2 / 4 / 6 / 8% of the enemy's: cut 100 / 90 / 60 / 30%, from 8% nothing |
| Shown | on the scoreboard to all, in steps of 50, "Shut Down" when it is paid | the same in **steps of 20**, only the shutdown after the cut, hidden at 0 |

- **Riot hides the thresholds**, so 2, 4, 6 and 8% are our choice. League also weighs XP, towers and monsters, we only gold. The cut never touches `b` itself.
- The rate is the one before the payment. All deaths of a tick use the state from its start. A death that no enemy hero had a part in (R23) pays and changes nothing.
- One difference: the shown number is renewed only at each full 30 s and when a hero dies. 80 gold from a camp taken unseen is 2% of a team's gold at 8:00 and could flip a step at once.
- Not found: the minutes in which League pays smaller early assists (left out), and whether a cut shutdown is lost at death (ours: yes). The 1 per 5 comes from an older copy of the wiki [32].

### Ranks: change

| Rank | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---:|---:|---:|---:|---:|---:|
| Costs | 250 | 350 | 450 | 550 | 650 | 750 |
| Earned in all | 250 | 600 | 1,050 | 1,600 | 2,250 | 3,000 |

Each rank: **+40 HP and +3%** damage (was 25 and 2%), with the same exceptions as today, camps among them. A lead must never speed up the jungle. The same 300 gold is a whole rank early and less than half a rank late: help for those behind that needs no rule of its own.

### Death and gates: borrow

- Wait = **8 s + 1 s for each full 45 s played, at most 25 s**. 3:00 = 12, 6:00 = 16, 9:00 = 20, 12:00 = 24, from 12:45 on 25. Nothing else changes it.
- Gate HP **2,400** (was 3,000), so each piece is 600. Everything else about gates, cores and waves stays.

### Camps: borrow the risk, create the break

| Camp | HP | Damage | Attack |
|---|---:|---:|---|
| Fang | 2,400 (was 1,800) | 40 (16) | Bite every 2 s. Starts at **2.2 m** (was 1.8), **new tell of 15 ticks** in which it stands still and keeps its eyes on its target, lands on its target within **2.8 m** |
| Shell | 2,700 (2,000) | 60 (24) | Slam every 3 s, tell of 21 ticks as today |
| Ember | 3,000 (2,200) | 50 (20) | Bolt every 2.5 s, **new tell of 15 ticks**, aim locks when it leaves |

- **Abilities hit camps in full.** Jinwoo's Q goes from 36% to 100%, so it feels as good as in a fight. Braum's Q alone keeps a share: **180%** (was 140%). He is then about 10% slower than Jinwoo. Every new hero is measured on the first round, target within 10% of Jinwoo.
- Kill: 80 gold and 12% healing, back after 90 s. All as today. The healing no longer covers the damage unless you block or step aside.
- **Break (ours).** A perfect block of any camp attack brings it to its knees for **60 ticks**: it does nothing, does not even turn, a running tell stops, and it takes **double damage from everyone**, a thief too. Its next attack starts 15 ticks after it stands up at the earliest. The guard is spent and pays no other bonus (R42).
  - *You feel:* the crack, two seconds of free punches, health saved. *He answers:* W is gone for 10 s, now is the time to raid.
- **The leash, as League means it (R89).** Theirs: a ring of 650 units, 450 for Gromp, about twice a punch. Patience runs out outside it, then the camp walks home and heals [33]. Dota's give up 5 s after they leave 400 units [34]. Ours:
  - **Ring of 4.0 m** around its home (was 7), to the middle of the hero, edge included. Only a living hero inside who has hurt it in the last 4 s can be its target. A shot still in the air when its hero dies counts from the place where he fell.
  - **Hits from a hero outside the ring do nothing**, judged by where he stands when they land. They do not wake it.
  - **Patience: 30 ticks.** Each tick without a valid target takes one. It is full again only after 60 ticks in a row with one, so stepping in and out does not help. While the camp kneels after a break, patience stands still.
  - At zero it walks home at 6 m/s, cannot be targeted or hurt, forgets everyone, and has full HP and patience when it arrives. League lets you win it back for 6 s. We do not.
  - The ring shows on the ground to whoever fights it, and empties like a clock while patience runs.
- **Ties, fair for both sides.** Equal damage and equal distance: it keeps its current target. Without one it goes for the hero of the team whose half it does **not** stand on, then the lowest seat. The owner has the small advantage, and no colour does.
- Timers stay as they are: only for a death your team has seen. League showed more in 2025 and had to announce a cut.

### The Smith: create

| | Today | New |
|---|---|---|
| Comes at | 2:30, 5:30, 8:30, 11:30 | the same |
| Strikes | +4, +16, +28 s | **+4, +12, +20, +28, +36 s** |
| Stays | 36 s | **44 s**, the last one until 12:14 |
| Rams for the claim | 1 | **1, 2, 3, 4** by visit, all in the next wave of the chosen lane, behind the usual ones |
| Gift | none | **Forged Guard** for the claimer's team |

- *Why five strikes:* two blocks are needed. If each strike is blocked 3 times in 10, three strikes give a claim in 22% of visits, five in 47%. At 5 in 10 it is 50% against 81%. That needs **two blockers**: W takes 10 s and strikes come every 8, so one hero alone gets only three tries and stays at 22 and 50%.
- **Forged Guard (ours).** All living heroes of the team get it for **60 s (1,800 ticks)**, wherever they are. Death ends it, coming back does not renew it.
  - While it lasts, a perfect block of an **enemy hero's** hit also sends the Smith's own return: after 14 ticks, from the place of the block, toward the cursor at the press, 15 m far, 2 m wide, 20 m/s, 12% of maximum HP, never deadly, 1.5 m push, each enemy hero once. Same shot, same look as in the pit.
  - A return can be blocked and never makes another return. Blocks of minions, camps and the Smith's strike give none from the buff.
  - *You feel:* for one minute your block is a weapon. *They answer:* a cheap jab or a minion eats the guard, stand out of the line, wait a minute, or kill him first.
- The claim itself pays no gold. Rams are worth 32 each to whoever stops them, so four rams are also 128 gold for the defenders.
- A trade stays open: whoever skips the pit has about a minute alone with a gate that now pays in pieces.

## Looked at and left out

| Idea | Why not |
|---|---|
| Gold for first blood and first gate | More lead for the first good minute, in matches with few minutes |
| Objective bounties, extra gold for the team behind | The bounty already does it. League switches the bounties of the losing team off while these run [29] |
| Losing gold on death, buyback | Our gold is never spent, so there is nothing to lose or to buy with |
| Red and blue buffs | A good reason to raid, but one more thing to learn. Look again if raids stay rare |
| Running faster from the fountain | The walk is 13 s. Not worth a rule |
| A second boss, or one that decides the last minutes alone | Riot took one out, and Unite's felt like a coin flip |

## What changes in the papers

| Ruling | Replaces |
|---|---|
| R78, R80, R94: half pay, gate pieces | SPEC 08 rows "last hit" and "gates". "No proximity duplications" stays true. `docs/UNITS.md` "pay from `tick.Deaths` and nothing else": pieces are paid from a gate's HP before and after the hits |
| R88: bounty (R79 and R85 fall) | SPEC 08 "takedown 120" and "assist 40". R22, R23, R54, R56 stay |
| R81: death, ranks | SPEC 07 "5 + floor(elapsed / 90)", SPEC 08 "each 400 gold" and "25 HP and 2 points", SPEC 38 "the 400-gold rank" |
| R81: which screw first | SPEC 08 "if gold leads dominate, halve rank bonuses first". Now first our own bounty thresholds (2 to 8%), then the rank worth. League's ratios are never touched |
| R82, R83, R89: camps, break, leash, ties | SPEC 06 "leash 7", SPEC 09 table, "lost for 2 s", "nearest then ID on ties". R59 falls. R42 gets the break |
| R84, R87: Smith | SPEC 07 "expires at 12:06", SPEC 10 rows +4/+16/+28 and +36, "a single additional ram", "cap at one bonus" |
| R86: Forged Guard | SPEC 14 "never reflect player attacks" stays true for Braum's own W, the Forged Guard is the one exception |

Acceptance cases: **T02** the steady attacker does 130 a second instead of 100, times stay near 28 / 53 / 81 s, worked out anew. **T03** drags the camp past 4.0 m instead of 7. **T12** rams by visit. **T24** 12:13 plus 29 ticks, and 12:14. T11 and T13 stay.

## Tickets that follow

| Ticket | From this page | Tests that change |
|---|---|---|
| T-067 | Half pay, gate pieces and HP, ranks, death | `GoldTests`, `RankTests`, `RespawnTests`, `EconomyAliveTests`, `LaneTests.Numbers_of_section_07`, `LanesAliveTests.A_gate_against_one_wave` |
| T-076 | The bounty | `GoldTests` and `EconomyAliveTests` (kill and assist) |
| T-068 | Camps, break, leash, ties. Measures Kite with his Q | `CampTests`, `CampsAliveTests`, first round of each hero |
| T-069 | The Smith's clock and rams | all of `SmithTests` |
| T-070 | Forged Guard | none |
| T-074 | Show it: bounty, gate pieces, ring and tells, 60 s on the guard button, rams on the pit timer | message sizes |
| T-071 | Measure again with real bots | none |

**T-071 looks for:** half are over between 12:30 and 14:00, at most 30% reach 15:00, first gate 8:00 to 11:00, the team ahead by a rank at 8:00 wins 60 to 75%, at least 1 in 4 comes back, **the last claimer of the Smith wins at most 65%**. One screw at a time: length, the 45 in the death time. Leads, our bounty thresholds. Smith, rams 1, 1, 2, 3.

**Still open:** Forged Guard and the five strikes were never played, only thought through.

## Sources

Read on 22 December 2026. "Told by" means a news site or wiki, not the makers.

- [1] Riot, comeback mechanics, 25 Feb 2022: https://www.leagueoflegends.com/en-us/news/dev/quick-gameplay-thoughts-2-25-comeback-mechanics/ · [2] Riot, season 2 preview, 15 Apr 2025: https://leagueoflegends.com/en-us/news/dev/dev-season-2-gameplay-changes-preview/
- [3] Riot, patch 25.09: https://www.leagueoflegends.com/en-us/news/game-updates/patch-25-09-notes/ · [4] Riot, bounty changes, 14 Mar 2019: https://archive.runeterra.net/na/developer-corner/BQEfgyrs
- [5] Told by Dotabuff, 28 Sep 2014: https://dotabuff.com/blog/2014-09-28-never-give-up-never-surrender-patch-682-initial-reactions · [6] Told by PC Invasion, autumn 2014, the quarter is its estimate: https://www.pcinvasion.com/?p=86866
- [7] Riot, Swiftplay, 25 Nov 2024: https://www.leagueoflegends.com/en-us/news/dev/dev-introducing-swiftplay/ · [8] Told by Sportskeeda, patch 14.21: https://www.sportskeeda.com/esports/all-bounty-changes-league-legends-patch-14-21-explained
- [9] Riot, 2026 season preview, 1 Dec 2025: https://leagueoflegends.com/en-us/news/dev/dev-2026-season-one-gameplay-preview · [10] Riot, patch 26.1: https://leagueoflegends.com/en-us/news/game-updates/patch-26-1-notes/ and Swiftplay: https://leagueoflegends.com/en-us/news/dev/dev-a-swifter-swiftplay
- [11] A Rioter on plates, 2019: https://devtrackers.gg/leagueoflegends/p/a26b7ce6-what-s-the-deal-with-the-turret-plate-changes · [12] League wiki, respawn: https://wiki.leagueoflegends.com/en-us/Respawn
- [13] Dota wiki, respawn, undated: https://dota2.fandom.com/wiki/Respawn · [14] Told by Dot Esports, 6 Aug 2024: https://dotesports.com/?p=1306657
- [15] Told by Blizzard Watch, Oct 2015: https://blizzardwatch.com/2015/10/05/heroes-death-timers-testing/ · [16] Liquipedia, Dota 7.42: https://liquipedia.net/dota2/Version_7.42
- [17] Riot, state of the jungle, 7 Dec 2022: https://www.leagueoflegends.com/en-us/news/dev/preseason-2023-state-of-the-jungle/ · [18] Riot, jungle plans, 12 Aug 2022: https://www.leagueoflegends.com/en-us/news/dev/lol-pls-preseason-2023-jungle-changes/
- [19] Riot, 30 Apr 2021: https://leagueoflegends.com/en-au/news/dev/quick-gameplay-thoughts-april-30 · [20] Told by PCGamesN, 2025: https://www.pcgamesn.com/league-of-legends/lols-new-jungle-timers-are-making-tracking-too-easy-and-riots-on-the-case
- [21] Riot, Wild Rift 5.2: https://wildrift.leagueoflegends.com/en-gb/news/game-updates/wild-rift-patch-notes-52 · [22] Liquipedia, Roshan: https://liquipedia.net/dota2/Roshan and 7.33: https://liquipedia.net/dota2/Archive:Version_7.33
- [23] TheGamer with the producer, 23 Aug 2022: https://www.thegamer.com/pokemon-unite-interview-sky-ruins-rayquaza/ · [24] PC Gamer, 26 May 2026: https://pcgamer.com/games/moba/deadlock-new-midlane-objective-turned-games-into-such-a-mid-only-fiasco-that-it-only-lasted-one-weekend-though-valves-still-experimenting
- [25] Interview with Unite's producer: https://www.pocketmonsters.net/content/Pokemon_UNITE_Interview_Masaaki_Hoshino · [26] Battlerite's makers, Sep 2016: https://twinfinite.net/2016/09/battlerite-developer-interview/
- [27] Told by PCGamesN: https://pcgamesn.com/heroes-storm-developer-interview-reveals-unique-details-15min-matches · [28] Riot, Nexus Blitz revival: https://www.riotgames.com/en/news/reviving-nexus-blitz
- [29] Riot, patch 2025.S1.3: https://www.leagueoflegends.com/en-us/news/game-updates/patch-2025-s1-3-notes/ · [30] League wiki, champion gold bounties: https://wiki.leagueoflegends.com/en-us/Champion_gold_bounties and Riot, patch 14.21: https://www.leagueoflegends.com/en-us/news/game-updates/patch-14-21-notes/
- [31] Riot, patch 26.3: https://leagueoflegends.com/en-us/news/game-updates/patch-26-3-notes/ · [32] Copy of the wiki page at patch 25.14: https://websnapshot.pages.dev/html/readit.site_a_O7s3k_Champion_gold_bounties.html
- [33] Riot, patch 12.22: https://www.leagueoflegends.com/en-sg/news/game-updates/patch-12-22-notes/ and the wiki: https://wiki.leagueoflegends.com/en-us/Monsters · [34] Liquipedia, neutral creeps: https://liquipedia.net/dota2/Neutral_Creep
