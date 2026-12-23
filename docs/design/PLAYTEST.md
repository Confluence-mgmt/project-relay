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
| forgets | notices a ready button after 0.2 to 2 s, misses one threat in four, uses a chance two times in three | our guess |
| judges a fight | wrong by 25%, and stays wrong for ten seconds | our guess |

**What he cannot do:** ward, plan, learn, talk, bait, use the shop. He farms about a third of the minions. Two teams of him are fair to each other, so what separates them is luck and rules.
A guess that is wrong moves the numbers against bots more than those of the buttons. Read the wins as "clearly too strong" or "clearly not", nothing finer.

## It would have found all four

On relay-1.29, the version of Michael's first match, it says (kept as `Tests/Relay.Tools.Tests/Playtest/relay-1.29.txt`):

FOUR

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
<!-- playtest: to here -->
