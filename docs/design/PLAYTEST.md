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
| Does a lead run away? | Six average people, equal teams: gold, ranks and who wins, by minute |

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
| "This bot is fucking OP. I haven't killed him once" | Three average people win 0% against regular bots. One alone has 0.17 kills for each death |
| "Bots hiding in bushes" | In 63% of the matches a bot stands in brush for more than 3 s. But only 0.1% of the damage comes from there: it looks abusable, and these bots do not abuse it |

It does not complain about Q and E, which he liked, except that every button dies during his own blow.

## Benchmarks that were looked for and not found

- **Time to the first item in League:** no measured number. The first trip to the shop is at about 4:45, with 1,400 to 1,650 gold ([locarys](https://medium.com/@locarys/back-timers-and-power-spikes-df9cf7a75bd1),
  Diamond and up, worked out from purchases). We compare our first rank with that until there is a shop.
- **How often people beat League's bots:** Riot's two articles on them give no number.
- **How long someone in League has nothing to do**, and how often a skill shot hits: nothing usable. These limits are our own choice and say so.
- **Deaths a match:** 83 in all, 8.3 a player, over 1.1 billion games of 2026 ([yearin.lol](https://yearin.lol/statistics), a fan page on Riot's data, may include short modes). Length about 28 minutes,
  25:43 to 29:46 by rank ([Dot Esports](https://dotesports.com/league-of-legends/news/how-long-is-an-average-league-of-legends-match), 2021).

## Judged

Nothing yet.

## The last run

<!-- playtest: from here on scripts/playtest.sh writes -->

**relay-1.30: 19 things are suspicious, 46 are fine.** 640 matches, 40 of each kind, seeds 9800 to 9839.

| Suspicious, worst first | Compared with | Look at |
|---|---|---|
| A hero without an order lets himself be hit and never hits back, also after his target has died | at least 1. A champion of League without an order attacks who is near (wiki, Basic attack) |  |
| There is no attack-move | at least 1. League and Dota have it on A, and SPEC 04 promises it. Without it a click beside a minion is a step into the enemy |  |
| Three average people win 0% against three beginner bots. The same heads with a machine's hands win 77.5% | at least 70. Ours, from R110: three average people should clearly beat the easy bots | 40 matches |
| Three average people win 0% against three regular bots. The same heads with a machine's hands win 0% | at least 35. Ours: BotSkill calls regular "about what most people who play now and then can do", so about 50 | 40 matches |
| One average player has 0.26 kills for each death against beginner bots | at least 1.2. Ours, from R110: against the easy bots he should win his fights |  |
| One average player has 0.16 kills for each death against regular bots | at least 0.7. Ours: against his equals it would be about 1. League as a whole has as many kills as deaths (yearin.lol) |  |
| **Jinwoo W** for 88% of its time the body looks away from the cursor | 0% for Braum E and Fiora W of League, which are set in a direction | walks 0 degrees, cursor at 45, from tick 0 of 6 |
| **Kite W** for 88% of its time the body looks away from the cursor | 0% for Braum E and Fiora W of League, which are set in a direction | walks 0 degrees, cursor at 45, from tick 0 of 6 |
| **Jinwoo W** guards for 0.20 s, so it asks for split-second timing | Fiora W 0.75 s, Riven E 1.50 s, Jax E 2.00 s, Braum E 3.00 s |  |
| **Kite W** guards for 0.20 s, so it asks for split-second timing | Fiora W 0.75 s, Riven E 1.50 s, Jax E 2.00 s, Braum E 3.00 s |  |
| In 71.88% of the matches a bot stands in brush for more than 3 s | at most 25. Ours: walking through a patch of 6 m takes 1.1 s, and no bot has a plan to hide | 13.8 s in alone-regular-kite, seed 9828, tick 17122 |
| **Dead presses** 8 of 11 buttons do nothing when pressed during his own blow, up to 27% of the presses (braum.E). In matches that is 11% of all presses, and 25% more die in his own casts | in League the new order takes the place of the windup (wiki, Basic attack), so 0% | ticks 1 to 9 of the 33 of an attack; alone-regular-jinwoo, seed 9800, tick 683 |
| **Jinwoo R** takes 0.90 s from the press until it is out | middle one of 6 of its kind 0.55 s: Ashe R 0.25, Riven R 0.25, Braum R 0.50, Jinx R 0.60, Ezreal R 1.00, Lux R 1.00 | tick 27 of the cast |
| Whoever walks away from fists that are 1.5 m behind him is hit 3 times in five seconds, by basics alone | at most 2. Ours: at the same speed the blow costs the hunter his place, so one hit, and a second for a faster one | jinwoo after braum 3, jinwoo after jinwoo 1, jinwoo after kite 1, braum after jinwoo 1, braum after braum 1, braum after kite 1 |
| **Jinwoo R** holds him on the spot for 1.50 s | the longest cast of the known ones is 1.00 s |  |
| Whoever attacks from brush is seen for 1.5 s | at least 2. League shows whoever attacks from brush for 2 s (wiki, Brush) |  |
| For 40.15% of the match there is nothing to do | at most 33. Ours: a third of a match without an enemy, a camp or a gate in 12 m. Riot shortens dead time on purpose (PACE.md, source 10) |  |
| For 17.1% of the match he is alive, on the map, and nothing is there | at most 15. Ours: alive, out of the base, and nothing there |  |
| The longest time with nothing to do is 32.76 s in a usual match | at most 30. Ours: longer than the longest wait after a death | people, seed 9834, tick 21674 |

To see a tick of a match: `relay-tools playtest watch <kind> <seed> m.replay`, then `relay-tools replay-page m.replay m.html`.

| Average player | Wins | Kills | Deaths | Matches without a kill of his |
|---|---:|---:|---:|---:|
| One, as braum, with and against beginner bots | 15% of 40 matches | 0.5 | 7.0 | 58% |
| One, as jinwoo, with and against beginner bots | 28% of 40 matches | 5.3 | 6.8 | 0% |
| One, as kite, with and against beginner bots | 8% of 40 matches | 1.1 | 12.2 | 30% |
| One with and against beginner bots | 17% of 120 matches | 2.3 | 8.7 | 29% |
| One, as braum, with and against regular bots | 15% of 40 matches | 0.7 | 9.0 | 43% |
| One, as jinwoo, with and against regular bots | 28% of 40 matches | 3.1 | 8.9 | 5% |
| One, as kite, with and against regular bots | 10% of 40 matches | 1.0 | 12.1 | 38% |
| One with and against regular bots | 18% of 120 matches | 1.6 | 10.0 | 28% |
| One, as braum, with and against strong bots | 15% of 40 matches | 0.4 | 10.1 | 65% |
| One, as jinwoo, with and against strong bots | 8% of 40 matches | 2.1 | 10.3 | 5% |
| One, as kite, with and against strong bots | 3% of 40 matches | 0.4 | 12.5 | 68% |
| One with and against strong bots | 8% of 120 matches | 1.0 | 11.0 | 46% |
| The same three with a machine's hands against beginner bots | 78% of 40 matches | 2.4 | 3.0 | 0% |
| The same three with a machine's hands against regular bots | 0% of 40 matches | 1.7 | 4.5 | 0% |
| The same three with a machine's hands against strong bots | 0% of 40 matches | 1.0 | 4.9 | 3% |
| Three against beginner bots | 0% of 40 matches | 1.9 | 4.9 | 0% |
| Three against regular bots | 0% of 40 matches | 1.0 | 4.9 | 3% |
| Three against strong bots | 0% of 40 matches | 0.5 | 4.6 | 20% |

| Two equal teams of average people | 3:00 | 5:00 | 8:00 | 11:00 |
|---|---:|---:|---:|---:|
| Gold between the teams, in % of what a team has | 13.5 | 9.2 | 5.8 | 5.5 |
| Ranks between the two in a lane | 0.6 | 0.6 | 0.6 | 0.6 |
| Who has more gold wins, in % | 47.5 | 56.4 | 55.0 | 56.4 |

Fine:

- **Braum E** takes 0.10 s from the press until it is out, holds him on the spot for 0.27 s, for 0% of its time the body looks away from the cursor
- **Braum Q** takes 0.20 s from the press until it is out, hits 68% of people who walk about and step aside after 0.25 s, holds him on the spot for 0.40 s, for 0% of its time the body looks away from the cursor
- **Braum W** takes 0.00 s from the press until it is out, holds him on the spot for 0.00 s, for 0% of its time the body looks away from the cursor, guards for 1.00 s
- **Jinwoo E** takes 0.00 s from the press until it is out, holds him on the spot for 0.00 s, for 0% of its time the body looks away from the cursor
- **Jinwoo Q** takes 0.17 s from the press until it is out, hits 61% of people who walk about and step aside after 0.25 s, holds him on the spot for 0.00 s, for 0% of its time the body looks away from the cursor
- **Jinwoo R** hits 0% of people who walk about and step aside after 0.25 s, for 0% of its time the body looks away from the cursor
- **Jinwoo W** takes 0.00 s from the press until it is out, holds him on the spot for 0.00 s
- **Kite E** takes 0.00 s from the press until it is out, holds him on the spot for 0.17 s, for 0% of its time the body looks away from the cursor
- **Kite Q** takes 0.20 s from the press until it is out, hits 10% of people who walk about and step aside after 0.25 s, holds him on the spot for 0.40 s, for 0% of its time the body looks away from the cursor
- **Kite R** takes 0.80 s from the press until it is out, hits 0% of people who walk about and step aside after 0.25 s, holds him on the spot for 1.00 s, for 0% of its time the body looks away from the cursor
- **Kite W** takes 0.00 s from the press until it is out, holds him on the spot for 0.00 s
- An average player among his equals dies 0.41 times a minute, 0.06% of the deaths leave no chance to answer, 0.06% of the deaths begin with a blow from nowhere, From 70% HP or more he is dead 6.73 s after the first blow, For 10.73% of the match he walks about below 40% HP, The first rank comes after 1.55 minutes, For 0.6 s a match an enemy hero sits unseen in brush within 9 m, 0.06% of the damage between heroes comes out of brush, At 8:00 two equal players in a lane are 0.55 ranks apart, The team with more gold at 5:00 wins 56.41%, 8.48% of the clicks miss what he wanted to hit

<!-- playtest: to here -->
