# Brush that is fair

T-096. Michael, after his first whole match: the enemy bots "were like hiding in bushes", there are "a lot of bushes", "too abusable".

**In short.** The bots did not hide. Their way home and to the lane ran right through the bush, and they stopped in it to recall. But a person could have abused it: from the bush an archer did half as much damage again, and was seen only a sixth of the time.
Now each half of a lane has one small patch, back in the jungle, too far to shoot into the lane from. And whoever attacks out of brush is seen until he has been outside of it for 1.5 seconds.

## Why the bots stood there

No bot has a plan that knows brush. 200 whole matches of six regular bots (Braum, Jinwoo and Kite on each side), old map:

| In brush | A match, all six together |
|---|---:|
| Time | 47 s, 1% of their lives, in 55 visits |
| Half of the visits were shorter than | 0.7 s |
| Walking through | 38 s |
| **Recalling** | **7 s: 1.5 times a match, 5 seconds without moving** |
| Everything else: aiming, last hits, waiting | 2 s |

The old patch filled the whole way between the outer camp and the lane, wall to wall. Everybody who went from one to the other vanished for a moment. Whoever fled from the lane had been out of sight of his foes for 4 seconds just when he came through it, and that is when a
bot recalls. So what Michael saw was a hero standing still in a bush. For T-097 nothing has to change: with the new map 1 recall in 50 matches starts in brush.

## What a person could do with it

The bots never tried it, so a throwaway one did: a Kite who stands at the lane end of her own patch from 0:20 to 10:00, shoots every hero and every last hit in reach, and leaves only below 30% HP. The other five are regular bots. 400 matches each, everything only while she camps.

| | Seen while she stands there | Damage to heroes | Damage taken |
|---|---:|---:|---:|
| **Old map, old rule** | **17%** | **4,900** | 2,000 |
| The same spot without any brush | 61% | 3,350 | 2,200 |
| Old map, new rule | 56% | 3,300 | 2,100 |
| **New map, new rule** | **62%** | **3,300** | 2,100 |

So Michael is right: 46% more damage for standing in a bush. Either change alone takes that away. We take both: the map, because the lane should be readable, and the rule, because Thread and Rail already reach further than 7 m, and later heroes may too.

## How others do it

| | Where | What gives you away |
|---|---|---|
| League | [39 patches](https://wiki.leagueoflegends.com/en-us/Brush) on the big map, lanes included. You see into one only from inside, or with a ward | [An attack or a targeted spell out of it shows a small area around you for 2 seconds](https://wiki.leagueoflegends.com/en-us/Fog_of_war) |
| League, what they changed | For 2024 Riot [moved the brush of the middle lane outwards and that of the top lane into the river](https://www.leagueoflegends.com/en-us/news/dev/dev-season-2024-map-changes/), to give the one in the lane more time to see a jungler coming | |
| Dota | No brush. [Trees](https://dota2.fandom.com/wiki/Trees) stand in the forests between the lanes and take the sight away, and they can be cut down | [2 seconds as well](https://liquipedia.net/dota2/Fog_of_war), and every further attack starts them again |

Both have an answer that we do not have: wards, and cutting trees. Without one, a bush at the lane is stronger here than there. I found no public number for how far brush should be from a lane.

## What we do

| | Old | New |
|---|---|---|
| Patches | 4 | 4 |
| Place in the north-west, the others mirrored | 6 by 3 m around (-15, 19), across the whole way | 4 by 2.5 m around (-20, 13.25), beside it, where the ways from the outer camp and from the pit meet |
| Room to stand in | 17 m² | 6 m² |
| To the nearest place on the road | 1.5 m | **8 m**. The longest basic attack is 7 |
| Part of the lane that can be shot at from inside | 80 m² | **none** |
| After an attack from inside | seen for 1.5 s, then hidden again on the spot | **seen as long as he stays, and 1.5 s more** |

- **An ambush stays possible.** Someone who waits in the patch is seen from nowhere on the lane or in the pit. A Jinwoo who comes out of it is seen for 0.5 to 1.5 seconds, 0.9 on average, before dash and fist reach someone on the lane. Out of the old one it was 0.2, too short to do anything.
  Without any brush it is 1.1. Whoever stands near the jungle is in more danger than whoever stands behind his minions, and that is how it should be.
- **A jungler who just walks in** from the camp or the pit is seen 1.2 seconds before, and was 1.0. That comes from the 12 m of sight, not from brush.
- **In the jungle** the patch lies between two ways, 7 m from the camp. There it can surprise.
- **Running into a bush** still shakes off whoever does not follow. Only an attack from inside costs the cover.
- **Shooting from just outside and then stepping in** still hides him at once. We accept that: nobody can reach the lane from there, and whoever shoots again from inside is seen.
- **The ground is the same.** Every way, every wall and every length of a walk stays as it was.

## Before and after

200 whole matches each, six regular bots. A: Braum, Jinwoo, Kite on both sides. B: six Jinwoos.

| A match, all six together | A before | A after | B before | B after |
|---|---:|---:|---:|---:|
| Seconds in brush | 47.3 | **5.4** | 57.1 | **5.5** |
| Standing still in it | 8.7 | 0.1 | 10.1 | 0.2 |
| Unseen in it, with a foe within 12 m | 6.7 | 0.6 | 7.4 | 0.6 |
| Visits longer than 3 seconds | 1.6 | 0.03 | 2.0 | 0.04 |
| Recalls begun in it | 1.5 | 0.02 | 2.0 | 0.03 |
| Hits on heroes from brush, of all | 0.30 of 307 | 0.13 of 312 | 0.49 of 445 | 0.08 of 443 |
| of those on someone on the road | 0.08 | 0 | 0.08 | 0 |
| Deaths with a hit from brush in the last 5 seconds, of all | 0.08 of 10.8 | 0.02 of 11.6 | 0.11 of 19.1 | 0.01 of 21.2 |
| First blow of a melee hero who came out of hiding | 2.1 | 0.2 | 2.2 | 0.3 |
| Length in minutes | 13.5 | 13.6 | 13.6 | 13.5 |
| West wins, of 200 | 101 | 104 | 94 | 89 |

**What it costs.** Bots now surprise each other once in four matches instead of twice in each. That was chance, because their way led through the bush. A bot that waits in a patch on purpose would be something for later, not for now: Michael finds them strong enough.

**To look at again** when someone can lay a ward or a trap (Sable), when a hero gets a basic attack of more than 7 m (`MapTests` says so then), and when Michael has played against a person.
