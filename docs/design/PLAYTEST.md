# Our own playtest

One command plays as an average person would and writes the page below: `scripts/playtest.sh`. It asks what someone with ten years of League would ask in
his first ten minutes, so that Michael does not have to (R111). It finds what can be measured. Whether something looks good, sounds good or is fun it cannot say.

**How to read it.** The table of suspicious things is the page. The worst is on top, with the number, what it is compared with, and where to look.
Suspicious is a question, not a verdict: each one becomes a ticket, or a line in "Judged" with the reason.

**A new hero, item or benchmark** is a line in `Tools/Relay.Tools/Playtest/playtest.txt`. The heroes come from `HeroSheet.All`. Someone without a line shows up as suspicious.

## The questions

| Question | How it is measured |
|---|---|
| How long from the press until something happens? | Played on open ground, tick by tick. Compared with the middle one of abilities of the same kind in League and Dota. Suspicious from half more on |
| Can it hit a person? | Someone walks about, sees the cast, and leaves its line 0.25 s later by the shortest way. The same person faces the League abilities, with League's distances and walking speed. Suspicious at less than half of the middle one's chance |
| Do body and effect point where the player pointed? | He walks in eight directions and points in eight others. How much of the time does the body look elsewhere? |
| Does a press ever do nothing? | Every button at every tick of his own attack, and every refused press in the matches |
| Can he answer? | From the first blow to death. 0.6 s is eye and hand. Also: did the first blow come from someone nobody saw? |
| Is there always something to do? | No enemy, camp or gate in 12 m that his team sees. Split into dead, on the way back, and waiting |
| Is brush abused? | How long bots stand in it, how long an unseen enemy sits near the player, how much damage starts there |
| Can an average player win? | He plays alone among bots of each level, and three of him play against three bots |
| Does a lead run away? | Six average people, equal teams: gold, levels and who wins, by minute |

## The average player

He is written for this (`Person.cs`) and shares nothing with the bots of the game, or their mistakes would hide each other.

| He | Number | From |
|---|---|---|
| sees and reacts | 0.25 s, give or take 0.05, on top of 60 ms of line | An average gamer needs about 0.30 s and a good one 0.25 ([Claypool](https://web.cs.wpi.edu/~claypool/papers/reaction-time/paper.pdf), table 1, second hand there). He is quick, so whatever is too hard for him is too hard |
| moves the mouse | 0.094 s + 0.174 s for each doubling of way over size | [Fitts' law, measured with a mouse](https://www.yorku.ca/mack/chi2008.html), 16 people |
| hits the point | with a spread of size / 4.133, so a click on a minion can miss | the same paper |
| knows | his screen of 34 by 22 m and heroes on the minimap, if his team sees them | SPEC 04, 06 |
| leads a shot | by 70% of what is right, give or take 40 | our guess |
| forgets | notices a ready button after 0.1 to 2 s, misses one threat in four, uses a chance two times in three | our guess |
| judges a fight | wrong by 25%, and stays wrong for ten seconds | our guess |

**What he cannot do:** plan, learn, talk, bait, move as a team, use a shop. He gets about a quarter of the minions. So he is rather below the middle, above all when three of him play.

**What he knows and should not:** when his own camps come back to the tick, also those he did not see die. It helps the one in the jungle a little.

**The yardstick:** the same head also plays with the hands of a machine. Where the machine wins and the person does not, the bots are too quick for people. Where both lose, the head is
too simple to say more, and only the kills and deaths in the lane count. That is so against regular and strong bots today.

## It would have found all four

On relay-1.29, the version of Michael's first match, it says (kept as `Tests/Relay.Tools.Tests/Playtest/relay-1.29.txt`):

| Michael, 23 December | The page |
|---|---|
| R: "the cast time is way too long" | Jinwoo R takes 0.90 s, the middle one of its kind 0.55, and holds him for 1.50 s |
| W does not go where he points | For 88% of its time the body looks away from the cursor. The guard itself did stand where he pointed: only nobody could see that |
| "This bot is fucking OP. I haven't killed him once" | Three average people win 0% against regular bots, and 0% against beginners. One alone has 0.17 kills for each death |
| "Bots hiding in bushes" | In 71% of the matches a bot stands in brush for more than 3 s. But only 0.1% of the damage comes from there: it looks abusable, and these bots do not abuse it |

It does not complain about Q and E, which he liked, except that every button dies during his own blow.

## Benchmarks that were looked for and not found

- **Time to the first item in League:** no measured number. The first trip to the shop is at about 4:45, with 1,400 to 1,650 gold ([locarys](https://medium.com/@locarys/back-timers-and-power-spikes-df9cf7a75bd1),
  Diamond and up, worked out from purchases). We compare our first level with that until there is a shop.
- **How often people beat League's bots:** Riot's two articles on them give no number.
- **How long someone in League has nothing to do**, and how often a skill shot hits: nothing usable. These limits are our own choice and say so.
- **Deaths a match:** 83 in all, 8.3 a player, over 1.1 billion games of 2026 ([yearin.lol](https://yearin.lol/statistics), a fan page on Riot's data, may include short modes). Length about 28 minutes,
  25:43 to 29:46 by rank ([Dot Esports](https://dotesports.com/league-of-legends/news/how-long-is-an-average-league-of-legends-match), 2021).

## Judged

Nothing yet.

## The last run

<!-- playtest: from here on scripts/playtest.sh writes -->

**relay-1.42: 14 things are suspicious, 55 are fine.** 640 matches, 40 of each kind, seeds 75000 to 75039.

| Suspicious, worst first | Compared with | Look at |
|---|---|---|
| A hero without an order lets himself be hit and never hits back, also after his target has died | at least 1. A champion of League without an order attacks who is near (wiki, Basic attack) |  |
| On Hold a hero does not hit back either | at least 1. SPEC 04: H holds the place and attacks who is in range |  |
| There is no attack-move | at least 1. League and Dota have it on A, and SPEC 04 promises it. Without it a click beside a minion is a step into the enemy |  |
| Three average people win 2.5% against three regular bots. The same heads with a machine's hands win 25%. If that is little too, the head is too simple and this line says little | at least 35. Ours: a regular bot stands for somebody who "plays now and then and knows the game" (BotSkill), like our average person, so about 50 | 40 matches |
| **Kite W** for 88% of its time the body looks away from the cursor | 0% for Braum E and Fiora W of League, which are set in a direction | walks 0 degrees, cursor at 45, from tick 0 of 6 |
| **Kite W** guards for 0.20 s, so it asks for split-second timing | Fiora W 0.75 s, Riven E 1.50 s, Jax E 2.00 s, Braum E 3.00 s |  |
| Whoever walks away from fists that are 1.5 m behind him is hit 5 times in five seconds, by basics alone | at most 2. Ours: at the same speed the blow costs the hunter his place, so one hit, and a second for a faster one | jinwoo after braum 5, jinwoo after kite 3, jinwoo after jinwoo 1, braum after jinwoo 1, braum after braum 1, braum after kite 1 |
| **Braum R** takes 0.57 s from the press until it is out | middle one of 3 of its kind 0.25 s: Anivia W 0.25, Trundle E 0.25, Earthshaker Fissure 0.69 | tick 17 of the cast |
| One average player has 0.48 kills for each death against regular bots | at least 0.7. Ours: against his equals it would be about 1. League as a whole has as many kills as deaths (yearin.lol) |  |
| One average player has 0.82 kills for each death against beginner bots | at least 1.2. Ours, from R110: against the easy bots he should win his fights |  |
| Three average people win 52.5% against three beginner bots. The same heads with a machine's hands win 95% | at least 70. Ours, from R110: three average people should clearly beat the easy bots | 40 matches |
| Whoever attacks from brush is seen for 1.5 s | at least 2. League shows whoever attacks from brush for 2 s (wiki, Brush) |  |
| For 16.41% of the match he is alive, on the map, and nothing is there | at most 15. Ours: alive, out of the base, and nothing there |  |
| For 26.22% of the match he is alive with nothing near, on the way or waiting. Dead he is for another 9.82% | at most 25. Ours: a quarter of a match without an enemy, a camp or a gate in 12 m. Riot shortens dead time on purpose (PACE.md, source 10) |  |

To see a tick of a match: `relay-tools playtest watch <kind> <seed> m.replay`, then `relay-tools replay-page m.replay m.html`.

| Average player | Wins | Kills | Deaths | Matches without a kill of his |
|---|---:|---:|---:|---:|
| One, as braum, with and against beginner bots | 48% of 40 matches | 2.6 | 5.4 | 0% |
| One, as jinwoo, with and against beginner bots | 65% of 40 matches | 10.7 | 5.2 | 0% |
| One, as kite, with and against beginner bots | 55% of 40 matches | 2.9 | 9.3 | 3% |
| One with and against beginner bots | 56% of 120 matches | 5.4 | 6.6 | 1% |
| One, as braum, with and against regular bots | 28% of 40 matches | 1.5 | 5.4 | 25% |
| One, as jinwoo, with and against regular bots | 40% of 40 matches | 6.8 | 5.6 | 0% |
| One, as kite, with and against regular bots | 28% of 40 matches | 1.8 | 10.1 | 15% |
| One with and against regular bots | 32% of 120 matches | 3.3 | 7.0 | 13% |
| One, as braum, with and against strong bots | 30% of 40 matches | 0.4 | 7.7 | 65% |
| One, as jinwoo, with and against strong bots | 30% of 40 matches | 3.6 | 7.0 | 5% |
| One, as kite, with and against strong bots | 13% of 40 matches | 1.1 | 9.9 | 33% |
| One with and against strong bots | 24% of 120 matches | 1.7 | 8.2 | 34% |
| The same three with a machine's hands against beginner bots | 95% of 40 matches | 6.2 | 2.7 | 0% |
| The same three with a machine's hands against regular bots | 25% of 40 matches | 4.3 | 3.0 | 0% |
| The same three with a machine's hands against strong bots | 3% of 40 matches | 2.5 | 3.5 | 0% |
| Three against beginner bots | 53% of 40 matches | 4.5 | 3.4 | 0% |
| Three against regular bots | 3% of 40 matches | 3.4 | 4.0 | 0% |
| Three against strong bots | 0% of 40 matches | 1.3 | 5.0 | 8% |

| Two equal teams of average people | 3:00 | 5:00 | 8:00 | 11:00 |
|---|---:|---:|---:|---:|
| Gold between the teams, in % of what a team has | 15.8 | 11.2 | 9.8 | 7.7 |
| Levels between the two in a lane | 1.0 | 1.1 | 1.2 | 1.1 |
| Who has more gold wins, in % | 52.5 | 52.5 | 67.5 | 66.7 |

Fine:

- **Braum E** takes 0.10 s from the press until it is out, holds him on the spot for 0.27 s, for 0% of its time the body looks away from the cursor
- **Braum Q** takes 0.20 s from the press until it is out, hits 68% of people who walk about and step aside after 0.25 s, holds him on the spot for 0.40 s, for 0% of its time the body looks away from the cursor
- **Braum R** holds him on the spot for 0.73 s, for 0% of its time the body looks away from the cursor
- **Braum W** takes 0.00 s from the press until it is out, holds him on the spot for 0.00 s, for 0% of its time the body looks away from the cursor, guards for 2.00 s
- **Jinwoo E** takes 0.00 s from the press until it is out, holds him on the spot for 0.00 s, for 0% of its time the body looks away from the cursor
- **Jinwoo Q** takes 0.17 s from the press until it is out, hits 61% of people who walk about and step aside after 0.25 s, holds him on the spot for 0.00 s, for 0% of its time the body looks away from the cursor
- **Jinwoo R** takes 0.40 s from the press until it is out, hits 5% of people who walk about and step aside after 0.25 s, holds him on the spot for 0.80 s, for 0% of its time the body looks away from the cursor
- **Jinwoo W** takes 0.00 s from the press until it is out, holds him on the spot for 0.00 s, for 0% of its time the body looks away from the cursor, guards for 2.50 s
- **Kite E** takes 0.00 s from the press until it is out, holds him on the spot for 0.17 s, for 0% of its time the body looks away from the cursor
- **Kite Q** takes 0.20 s from the press until it is out, hits 10% of people who walk about and step aside after 0.25 s, holds him on the spot for 0.40 s, for 0% of its time the body looks away from the cursor
- **Kite R** takes 0.80 s from the press until it is out, hits 0% of people who walk about and step aside after 0.25 s, holds him on the spot for 1.00 s, for 0% of its time the body looks away from the cursor
- **Kite W** takes 0.00 s from the press until it is out, holds him on the spot for 0.00 s
- **Dead presses** every button answers at any moment of his own attack
- An average player among his equals dies 0.35 times a minute, The longest time with nothing to do is 26.42 s in a usual match, 0% of the deaths leave no chance to answer, 0% of the deaths begin with a blow from nowhere, From 70% HP or more he is dead 7.6 s after the first blow, For 10.4% of the match he walks about below 40% HP, The first level comes after 0.99 minutes, In 2.5% of the matches a bot stands in brush for more than 3 s, For 0.04 s a match an enemy hero sits unseen in brush within 9 m, 0.02% of the damage between heroes comes out of brush, At 8:00 two equal players in a lane are 1.18 levels apart, The team with more gold at 5:00 wins 52.5%, 8.69% of the clicks miss what he wanted to hit

<!-- playtest: to here -->
