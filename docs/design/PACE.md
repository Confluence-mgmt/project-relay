# Pace: gold, death, jungle and the Smith

Answers point 1 of `docs/VISION.md` (T-061, 22 December 2026). Numbers here replace the BUILD numbers of `SPEC.md` 07 to 10.

## For Michael: half a page

We read what League, Dota and five other games changed over the years, and why, and then played our own rules in hundreds of
matches between simple bots. Three things were wrong with ours:

- **Death was too cheap.** You were back at your gate after 11 to 18 seconds, and the killer had not scratched it. Most matches
  drifted to the clock at 15:00.
- **Nothing helped the team behind**, and nothing you did at a gate paid until it fell, and then nothing either.
- **The jungle was a chore**, without risk. The Smith gave one ram, so ignoring him was fine.

What a player will notice:

1. **Dying costs a wave early and a gate late.** 8 seconds at the start, 25 at the end.
2. **Every hero has a price on his head.** Lead your winning team and you are worth up to 300 gold. Keep dying and you are worth 60.
3. **Gates break in four pieces, and each piece pays.** A small push is a small win.
4. **Ranks get dearer.** Gold matters until the last minutes, and a lead is worth less the longer the match goes.
5. **Block a camp and it breaks.** A perfect block brings the beast to its knees: 2 seconds, double damage. A careless jungler limps
   out of his first round at half health, a good one is nearly full. Whoever wants to rob him waits until his block is spent.
6. **The Smith gives you his own trick.** Whoever claims him carries the **Forged Guard** for 60 seconds: your perfect blocks throw the
   blow back at the enemy, as his do. He also sends one ram the first time, two the second, then three, then four.

Points 5 and 6 are ours. The rest is borrowed and cut to our size. With the new numbers the bot matches last 13.3 minutes in the
middle, and 16 in 100 reach the clock instead of 81. Bots are not people: the first real matches decide.

## What our own simulation says

Throwaway bots on the real rules (T-051 to T-054 and T-060): last hits, fights when stronger, ganks, camps, pushing with more people alive.
They see through fog, and the Smith was only "stand there alone for 2 s, get the rams". 120 matches a row, six Jinwoos.

| Rules | Half are over by | 10 to 90% | Reach 15:00 | First gate falls | Gold lead at 8:00 |
|---|---:|---|---:|---:|---:|
| Today | 15.0 min | 14.1 to 15.0 | 81% | 12.2 min | 318 |
| **New, all together** | **13.3** | **11.5 to 15.0** | **16%** | **10.5** | **253** |
| New, but today's death times | 15.0 | 12.8 to 15.0 | 49% | 11.8 | 231 |
| New, without the price | 14.0 | 12.7 to 15.0 | 27% | 10.9 | 378 |
| New, without gold for gates | 13.7 | 11.9 to 15.0 | 21% | 10.7 | 247 |
| New, always one ram | 14.0 | 12.4 to 15.0 | 29% | 10.8 | 253 |
| New, but today's ranks | 13.6 | 12.0 to 15.0 | 23% | 10.9 | 306 |

- **Death time and gate health decide the length.** The price decides the size of a lead: a third smaller.
- **What it cannot tell:** whether a lead is too strong. The team ahead at 5:00 won about half of all matches under every rule set (give or take 5 points),
  because bots waste leads. T-066 and people have to answer that. The table used rams 1, 1, 2, 3. With 1, 2, 3, 4 it was
  the same within chance (13.3 min, 19%), so we take the one that is easier to remember.

| Measured | Today | New |
|---|---|---|
| Dead, then back at the own gate, death at 2:00 / 6:00 / 12:00 | 11 / 14 / 18 s | 16 / 21 / 29 s |
| What one killer alone gets off the gate meanwhile | 0 / 0 / 0 HP | 0 / 0 / 100 HP, up to 480 at 9:00. A gate needs a friend or a second wave |
| Fountain to the middle of a lane / to the pit | 13 s / 12 s | the same |
| Lone laner, last hits only, enemy does the same | 2,810 gold at 15:00, rank 6 at about 13:15 | 3,500, rank 6 at about 13:10 |
| Same laner on paper, every last hit (4.5 gold/s) | rank 6 at 9:14 | rank 6 at 11:14 |
| Best of six bots reaches rank 6 | 95% of matches, at 11.6 min | 43%, at 14.3 min |
| Jinwoo's first round, no block, no step | done at 74 s with 98% HP | done at 72 s with 54%. Dead in round three |
| Same, he blocks when he can | - | 65 s, 86% |
| Same, he also steps out of the slam | - | 68 s, 95% |
| Braum's first round, no block / blocks | 65 s, 100% | 80 s, 58% / 76 s, 88% |
| Two equal Jinwoos trade blows, one is 3 ranks ahead | wins with 7% HP left | wins with 14% left |

## What the others do, and why

LoL numbers are from patch 26.1 (January 2026) unless dated. Later patches were not checked.

| Topic | What they do | Why, in their words or numbers | What happened |
|---|---|---|---|
| Comebacks | LoL: shutdowns, objective bounties, extra XP for those behind | The way back should be hard but real, and earned by a mistake of the leaders, never given [1] | Changed again in 2019, 2022, 2024 and 2025 [1][3][4][8] |
| Bounties | LoL 25.09 (2025): extra gold only on a member of the team that is ahead [2][3] | In close games one shutdown threw either team far ahead [3] | Before that, 2019: farm counts too, because farm is a lead that no kill ever shows [4] |
| Too much help | Dota 6.82 (2014): big gold for the team behind | - | One fight could turn a match. Cut to about a quarter within days [5][6] |
| Weak victims | LoL Swiftplay, LoL 14.21: whoever keeps dying is worth less [7][8] | Hunting the weakest player should not pay [7] | - |
| Gates | LoL: plates in every tower that stay all match, 120 gold each on the outer one [9][10] | Small steady rewards for pushing [9] | 2019: plates made leads snowball, so bounties and later nerfs had to follow [4][11] |
| Death time | LoL 10 s at level 1 to 52.5 s at 18, up to half more late [12]. ARAM about 11 to 40 s [12]. Swiftplay 10 to 40 s [10]. Dota 12 to 100 s [13] | LoL 2024: 4 s more at levels 1 to 8, because early deaths meant little [14]. Heroes 2015: 9 to 15 s at level 1, same reason [15] | Swiftplay feared that short timers stall the end, and added stronger waves [10] |
| Dead time | LoL: faster walk back to the lane [10] | Less time without a decision | - |
| Income | Dota 7.42: passive gold flat at 90 a minute, no longer rising [16]. Swiftplay: a share for a missed last hit nearby [7] | - | - |
| Wave clock | LoL: first wave at 0:30, waves every 30, 25, then 20 s [9][10] | Into the action sooner, more chances to end [9] | We already have 0:00 and 25 s |
| Jungle risk | LoL 2023: less healing, slower first round [17] | Early raids on the jungler felt miserable [17] | They cut healing less than they now want [17] |
| Leash | LoL 2023: tight edge, then loosened [17] | Edges felt like a slap to new players [18] | Too tight took the mastery out [17] |
| Jungle lead | LoL 2021: camps return after 2:15 instead of 2:00, extra XP for a jungler behind [19] | One role decided too many matches [19] | - |
| Timers | LoL 25.17 (2025): full timers from one look at an empty camp | - | Too much. Riot announced a big cut for the next patch [20] |
| How many bosses | LoL 2026: Atakhan and Feats removed, epic monsters give less gold and are tougher [9][10] | Too many things at once. Losing teams need time to contest [9] | - |
| What a boss gives | Baron: buff and strong waves. In Swiftplay it survives death [10]. Wild Rift: attack buff, stronger wave and a siege machine [21] | Tools to end a match | - |
| Growing boss | Dota: Roshan is stronger each minute, and later kills drop more [22] | - | - |
| Boss at the end | Pokemon Unite: Zapdos shut the goals of the losers, Rayquaza strengthens the winners instead [23] | The maker calls it more of a buff than a debuff | Its reviewer had called the old one a coin flip [23] |
| All in the middle | Deadlock, May 2026: urn and boss both in mid | - | Everyone met in mid and the winner took both. Undone within days [24] |
| Short matches | Unite 10 min fixed [25], Battlerite 5 to 8 min [26], Heroes about 15 to 20 min [27] | A fixed end is easier to learn [25] | Nexus Blitz put events nearer to the leaders by accident, and fixed it [28] |

**The five reasons we take over:** a death must cost something from the first minute. Leading makes you worth hunting. Help for the losing
team is earned in a fight, and small. Rewards come in small pieces. One big thing on the map at a time, and it ends the match.

## The rules, for builders

Time in ticks at 30 a second, whole numbers, floors as in SPEC 32.

### Gold: borrow and simplify

| Rule | Today | New | Kind |
|---|---|---|---|
| Passive, last hits, assists (40), camps (80) | 1/s, 16, 20, 32 | the same | keep |
| Missed last hit | nothing | An enemy minion that dies to anything but a hero pays **half (8 / 10 / 16)** to the nearest living hero of the other team within 10 m, ties to the lowest seat. Never twice for one minion | borrow, change |
| Price of a hero | 120 | `own` = his gold minus the average of the killer's team (floor). `team` = his team's gold minus the killer's team's. If `own > 0`: 120 + max(0, min(own, team)) / 4. Otherwise 120 + own / 4, rounded toward zero. Then **60 to 300**. All gold as it stood when the tick began. Goes to whoever gets the takedown | change |
| Gate pieces | 0 | At 75, 50 and 25% HP: **60 gold**, split among living enemies of the gate within 12 m of its middle, rest to the lowest seat, nobody there, nobody paid. When it falls: **60 to each** of the three, dead or alive. One hit through several marks pays all of them | borrow, change |
| Boss, core | 0 | 0 | keep |

One formula does three jobs: shutdown, a cap on hunting the weakest, and a little help for the team behind. Half pay means that a beginner
who misses still grows, while a second hero in a lane adds nothing, so early 2v1s are not fed.

### Ranks: change

| Rank | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---:|---:|---:|---:|---:|---:|
| Costs | 250 | 350 | 450 | 550 | 650 | 750 |
| Earned in all | 250 | 600 | 1,050 | 1,600 | 2,250 | 3,000 |

Each rank: **+40 HP and +3%** damage (was 25 and 2%), with the same exceptions as today, camps among them. A lead must never speed up the jungle.
The same 300 gold is a whole rank early and less than half a rank late: help for those behind that needs no rule of its own.

### Death and gates: borrow

- Wait = **8 s + 1 s for each full 45 s played, at most 25 s**. 3:00 = 12, 6:00 = 16, 9:00 = 20, 12:00 = 24, from 12:45 on 25. Nothing else changes it.
- Gate HP **2,400** (was 3,000), so each piece is 600. Everything else about gates, cores and waves stays.

### Camps: borrow the risk, create the break

| Camp | HP | Damage | Attack |
|---|---:|---:|---|
| Fang | 2,400 (was 1,800) | 40 (16) | Bite every 2 s, **new tell of 15 ticks**. Lands only if the target is still within 1.8 m |
| Shell | 2,700 (2,000) | 60 (24) | Slam every 3 s, tell of 21 ticks as today |
| Ember | 3,000 (2,200) | 50 (20) | Bolt every 2.5 s, **new tell of 15 ticks**, aim locks when it leaves |

- **Abilities hit camps in full.** Jinwoo's Q goes from 36% to 100%, so it feels as good as in a fight. Braum's Q alone keeps a share: **180%** (was 140%).
  He is then about 10% slower than Jinwoo. Every new hero is measured on the first round, target within 10% of Jinwoo.
- Kill: 80 gold and 12% healing, back after 90 s. All as today. The healing no longer covers the damage unless you block or step aside.
- **Break (ours).** A perfect block of any camp attack brings it to its knees for **60 ticks**: it does nothing, a running tell stops, and it takes
  **double damage from everyone**, a thief too. Its next attack starts 15 ticks after it stands up at the earliest. The guard is spent and pays no other bonus (R42).
  - *You feel:* the crack, two seconds of free punches, health saved. *He answers:* W is gone for 10 s, now is the time to raid.
- **The edge.** Hits from a hero more than 7 m from its home do nothing. Patience is **2 s for the whole fight**: ticks without a valid
  target add up and are forgotten only at home. The ring on the ground shows while it fights and flashes when its patience runs.
- **Ties, fair for both sides.** Equal damage and equal distance: it keeps its current target. Without one it goes for the hero of the team whose half it does
  **not** stand on, then the lowest seat. The owner has the small advantage, and no colour does.
- Timers stay as they are: only for a death your team has seen. League showed more in 2025 and had to announce a cut.

### The Smith: create

| | Today | New |
|---|---|---|
| Comes at | 2:30, 5:30, 8:30, 11:30 | the same |
| Strikes | +4, +16, +28 s | **+4, +12, +20, +28, +36 s** |
| Stays | 36 s | **44 s**, the last one until 12:14 |
| Rams for the claim | 1 | **1, 2, 3, 4** by visit, all in the next wave of the chosen lane, behind the usual ones |
| Gift | none | **Forged Guard** for the claimer's team |

- *Why five strikes:* two blocks are needed. If each strike is blocked 3 times in 10, three strikes give a claim in 22% of visits, five in 47%.
  At 5 in 10 it is 50% against 81%. And W takes 10 s, strikes come every 8, so nobody can block two in a row: the team takes turns.
- **Forged Guard (ours).** All living heroes of the team get it for **60 s (1,800 ticks)**, wherever they are. Death ends it, coming back does not renew it.
  - While it lasts, a perfect block of an **enemy hero's** hit also sends the Smith's own return: after 14 ticks, from the place of the block, toward the cursor at the press,
    15 m far, 2 m wide, 20 m/s, 12% of maximum HP, never deadly, 1.5 m push, each enemy hero once. Same shot, same look as in the pit.
  - A return can be blocked and never makes another return. Blocks of minions, camps and the Smith's strike give none from the buff.
  - *You feel:* for one minute your block is a weapon. *They answer:* a cheap jab or a minion eats the guard, stand out of the line, wait a minute, or kill him first.
- The claim itself pays no gold. Rams are worth 32 each to whoever stops them, so four rams are also 128 gold for the defenders.
- A trade stays open: whoever skips the pit has about a minute alone with a gate that now pays in pieces.

## Looked at and left out

| Idea | Why not |
|---|---|
| Gold for first blood and first gate | More lead for the first good minute, in matches with few minutes |
| Objective bounties, extra gold for the team behind | The price already does it. League switches one off while the other runs [29] |
| Losing gold on death, buyback | Our gold is never spent, so there is nothing to lose or to buy with |
| Red and blue buffs | A good reason to raid, but one more thing to learn. Look again if raids stay rare |
| Running faster from the fountain | The walk is 13 s. Not worth a rule |
| A second boss, or one that decides the last minutes alone | Riot took one out, and Unite's felt like a coin flip |

## What changes in the papers

Rulings to add (next free numbers, R78 on):

| Ruling | Replaces |
|---|---|
| Gold: half pay, price, gate pieces | SPEC 08 table rows "last hit", "takedown", "gates", and "no proximity duplications" stays true. R22, R23, R41, R54, R56 stay |
| Rank costs and worth | SPEC 08 "each 400 gold", "25 HP and 2 points", 38 "the 400-gold rank" |
| Death time | SPEC 07 "5 + floor(elapsed / 90), capped at 15" |
| Gate HP 2,400 | SPEC 07 unit table |
| Camp numbers, break, edge, ties | SPEC 09 table, "lost for 2 s", "nearest then ID on ties". R59 falls. R42 gets the break as an addition |
| Smith: five strikes, 44 s, rams by visit, Forged Guard | SPEC 07 "expires at 12:06", SPEC 10 rows +4/+16/+28 and +36, "a single additional ram", "cap at one bonus". R5 stays, its end is 12:14. R6 stays |

Acceptance cases: **T02** the steady attacker does 130 a second instead of 100, times stay near 28 / 53 / 81 s, worked out anew. **T03** add the patience that adds up.
**T12** rams by visit. **T24** 12:13 plus 29 ticks, and 12:14. T11 and T13 stay.

## Tickets that follow

| | Ticket | Owns | Tests that change | New tests |
|---|---|---|---|---|
| A | **A death, a price and a rank that matter.** Everything under Gold, Ranks, Death and gates | `Sim/Match/**`, `Stages/Economy/**`, `Sim/Lanes/LaneNumbers.cs` | `GoldTests`, `RankTests`, `RespawnTests`, `EconomyAliveTests`, `LaneTests.Numbers_of_section_07`, `LanesAliveTests.A_gate_against_one_wave` | price at every corner, dead on the same tick, pieces, half pay, both sides equal |
| B | **Camps that bite and break.** Numbers, tells, break, edge, ties | `Sim/Camps/**`, `Stages/Camps/**`, the camp part of `Sim/Combat/**`, `CampBp` in the kits | `CampTests` (numbers, target, patterns, gives up, first route), `CampsAliveTests`, `First_route_times` of each hero | break, thief takes double, edge, tie from both sides, health after the first round |
| C | **The Smith in a real match**, with the new clock and rams | `Sim/Smith/**`, a new stage, `Sim/Bots/**` for F | all of `SmithTests` | T11, T12, T24 on the real map, everyone sees the line |
| D | **Forged Guard** | the guard in `Sim/Combat/**`, the return shot, a new status | none | block, no chain, death ends it, minion eats it |
| E | **Tell the player:** price in Tab and over the head, gate pieces, camp ring and tell, 60 s on the guard button, rams on the pit timer | protocol, client | message sizes | - |
| F | **Measure again with real bots** once T-066 plays whole matches | report only | - | half are over between 12:30 and 14:00, at most 25% reach 15:00, first gate 8:00 to 11:00, the team ahead by a rank at 8:00 wins 60 to 75%, and at least 1 in 4 comes back |

A and B can run side by side. C after T-059. D after C, and not beside B, because both touch the guard. E last. If F shows leads too weak or too strong, turn one screw only: the
4 in the price formula. If matches are too long or short: the 45 in the death time. T-062 may count on the rank worth and on W being used in the jungle.

**Still open:** Forged Guard, the new strikes, tells and edge were never played, only thought through. Kite was not measured, so B does that.

## Sources

Read on 22 December 2026. "Told by" means a news site or wiki, not the makers.

1. Riot, comeback mechanics, 25 Feb 2022: https://www.leagueoflegends.com/en-us/news/dev/quick-gameplay-thoughts-2-25-comeback-mechanics/
2. Riot, season 2 preview, 15 Apr 2025: https://leagueoflegends.com/en-us/news/dev/dev-season-2-gameplay-changes-preview/
3. Riot, patch 25.09: https://www.leagueoflegends.com/en-us/news/game-updates/patch-25-09-notes/
4. Riot, bounty changes, 14 Mar 2019: https://archive.runeterra.net/na/developer-corner/BQEfgyrs
5. Told by Dotabuff, 28 Sep 2014: https://dotabuff.com/blog/2014-09-28-never-give-up-never-surrender-patch-682-initial-reactions
6. Told by PC Invasion, autumn 2014, the quarter is its estimate: https://www.pcinvasion.com/?p=86866
7. Riot, Swiftplay, 25 Nov 2024: https://www.leagueoflegends.com/en-us/news/dev/dev-introducing-swiftplay/
8. Told by Sportskeeda, patch 14.21: https://www.sportskeeda.com/esports/all-bounty-changes-league-legends-patch-14-21-explained
9. Riot, 2026 season preview, 1 Dec 2025: https://leagueoflegends.com/en-us/news/dev/dev-2026-season-one-gameplay-preview
10. Riot, patch 26.1: https://leagueoflegends.com/en-us/news/game-updates/patch-26-1-notes/ and Swiftplay: https://leagueoflegends.com/en-us/news/dev/dev-a-swifter-swiftplay
11. A Rioter on plates, 2019: https://devtrackers.gg/leagueoflegends/p/a26b7ce6-what-s-the-deal-with-the-turret-plate-changes
12. League wiki, respawn: https://wiki.leagueoflegends.com/en-us/Respawn
13. Dota wiki, respawn, undated: https://dota2.fandom.com/wiki/Respawn
14. Told by Dot Esports, 6 Aug 2024: https://dotesports.com/?p=1306657
15. Told by Blizzard Watch, Oct 2015: https://blizzardwatch.com/2015/10/05/heroes-death-timers-testing/
16. Liquipedia, Dota 7.42: https://liquipedia.net/dota2/Version_7.42
17. Riot, state of the jungle, 7 Dec 2022: https://www.leagueoflegends.com/en-us/news/dev/preseason-2023-state-of-the-jungle/
18. Riot, jungle plans, 12 Aug 2022: https://www.leagueoflegends.com/en-us/news/dev/lol-pls-preseason-2023-jungle-changes/
19. Riot, 30 Apr 2021: https://leagueoflegends.com/en-au/news/dev/quick-gameplay-thoughts-april-30
20. Told by PCGamesN, 2025: https://www.pcgamesn.com/league-of-legends/lols-new-jungle-timers-are-making-tracking-too-easy-and-riots-on-the-case
21. Riot, Wild Rift 5.2: https://wildrift.leagueoflegends.com/en-gb/news/game-updates/wild-rift-patch-notes-52
22. Liquipedia, Roshan: https://liquipedia.net/dota2/Roshan and 7.33: https://liquipedia.net/dota2/Archive:Version_7.33
23. TheGamer with the producer, 23 Aug 2022: https://www.thegamer.com/pokemon-unite-interview-sky-ruins-rayquaza/
24. PC Gamer, 26 May 2026: https://pcgamer.com/games/moba/deadlock-new-midlane-objective-turned-games-into-such-a-mid-only-fiasco-that-it-only-lasted-one-weekend-though-valves-still-experimenting
25. Interview with Unite's producer: https://www.pocketmonsters.net/content/Pokemon_UNITE_Interview_Masaaki_Hoshino
26. Battlerite's makers, Sep 2016: https://twinfinite.net/2016/09/battlerite-developer-interview/
27. Told by PCGamesN: https://pcgamesn.com/heroes-storm-developer-interview-reveals-unique-details-15min-matches
28. Riot, Nexus Blitz revival: https://www.riotgames.com/en/news/reviving-nexus-blitz
29. Riot, patch 2025.S1.3: https://www.leagueoflegends.com/en-us/news/game-updates/patch-2025-s1-3-notes/
