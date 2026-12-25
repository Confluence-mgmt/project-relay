# Bots a person can beat

T-097, 23 December 2026. After R110: "This bot is the greatest player of all time. I haven't killed him once."

## What was wrong

The bots were slow to think and quick with the hand. A bot names its target, so every click hit. An order to attack holds by itself, so every blow landed. It pressed a button as soon as it was back. No
person does that. In the playtest (T-098) three average people won 2 of 40 against *beginner* bots. The same three with the hands of a machine won 31. So the hand was the difference, not the head.

## The three levels, as people

| Level | Who he is | What one sees |
|---|---|---|
| **Beginner** | In his first ten matches | Every second click on you lands beside you and is a step. He walks on before his blow has landed. Presses one button, looks what it did, and thinks of the next one 6 seconds later. Thinks he is stronger than he is, goes home with 20% HP, forgets the map. Does not stand around: while he waits he takes a step now and then |
| **Regular** | Plays now and then | The same mistakes, less often: 40% beside, 4 s between two buttons. Late in the match he goes with the others to end it |
| **Strong** | Plays every evening | Misses 3 clicks in 10, 2.5 s between two buttons, guards a kick that he sees from afar. Lets go of a foe who is gone, walks around a block, leaves a gate in time |
| *Exact* | Nobody. Only for tools and tests | No mistakes of the hand. This was "strong" until now. `relay-tools match --skill exact` |

The hero, gold, sight and rules are the same for all. A better level makes every mistake less often and none more often (a test holds that).

### How often he thinks further

Two numbers in `BotSkill` say how often a level is wise. They are thrown for a while, not at every look, or a bot would turn round all the time.

| | Beginner | Regular | Strong | Exact | Thrown for |
|---|---:|---:|---:|---:|---|
| `planPercent`, before 9:00 | 5% | 10% | 15% | 100% | 30 s |
| `latePlanPercent`, from 9:00 on | 30% | 85% | 100% | 100% | 30 s |
| `sensePercent`, the whole match | 5% | 40% | 90% | 100% | 10 s |

- **Plan** is the map: help another lane, go in with a wave, save a gate or core, hit a gate that falls soon. So before 9:00 a strong bot also mostly plays his own lane.
- **Sense** is the fight in front of him: give up a chase that is lost, walk around a raised block, do not follow a foe under his gate, and leave a gate while the way out can still be survived.
  Until the review it hung on the plan, so strong bots hit into blocks for most of the match.

### The second button of a pair

Some buttons only work after another one: Vex marks somebody with Twin Cut, and only then Lunge does anything; Afterimage only after Lunge. Everybody who plays him knows that, a beginner too. But a bot rested after every
button, for longer than a mark lasts, so in 144 whole matches beginner and regular bots leaped twice and never once used Afterimage (T-137).
So the second button of a pair waits for `chainTicks` instead of `restTicks`: 1.5 s for a beginner, 1.0 for regular, 0.5 for strong. After that he thinks of it as often as of any button, so a beginner is often too late.
It is a property of the button (`AbilityDef.IsSecondOfPair`), so a new hero gets it by saying so there. The same holds for the strike after a dash up to somebody: that is what Jinwoo's Phantom Step is for.

A bot also reckoned its own second button as not there, and that of its foe as there. So a Vex thought he would lose every even fight, and the better he judged, the less he fought. Now both count the same.

## Measured

On relay-1.37. The average player is that of `docs/design/PLAYTEST.md`. **All on seeds that were never used to set the levels:** matches with people on 120 (75000 to 75119), bots against bots on 200 (81000 to 81199).

| | Beginner | Regular | Strong |
|---|---:|---:|---:|
| Three average people win | **73%** | 2% | 0% |
| Kills for each death of those three | **1.4** | 0.8 | 0.4 |
| The same three with a machine's hands win | 99% | 48% | 8% |
| One average Jinwoo among bots, kills to deaths | 11.1 to 5.3 | 8.7 to 5.8 | 5.2 to 6.9 |
| The same with Braum / Kite | 2.5 to 6.1 / 2.8 to 10.7 | 1.1 to 7.0 / 1.9 to 11.3 | 0.5 to 7.9 / 0.9 to 11.9 |
| Two steady players (a test, very simple) and a beginner win against three | 143 of 200 | | |
| Beats the level below | | 193 of 200 | 187 of 200 |

- An earlier version of this page said 36 of 40 (90%) against beginners. That held only on the 40 seeds the levels were set with. Before T-097 it was 2 of 40.
- Against regular bots three average people fight almost as equals and still lose the match. That is the end of the match: bots go together from 9:00 on, and the simple head of the average player never does.
- With Braum and Kite the average player still dies more often than he kills, also against beginners. His head plays them badly (Kite walks into fists), so this says little about people. It is the first thing to ask
  Michael in the big test.

**Both steps are larger than the ticket asks.** Neighbouring levels should win 75 to 90 of 100. Regular against beginner is far above. Twenty settings were tried: whenever the beginner held
regular bots to 90, average people won only about half of their matches against him. His being beatable comes first (R110). Strong against regular is a little above, since strong bots no longer die at gates.

**Gates.** Of all deaths of strong bots, 4.8% are now by a gate on the way out, before 15.0% (120 matches each, seeds 71000 to 71119). What is left are mostly attempts to end the match with several foes around.

**Standing around.** Now and then a bot stood beside a gate or core for up to 12 s. The place it wanted was inside the building: every order ended where it stood, and each new one started its patience again.
Now it takes a step after about two seconds. The longest rest in 360 matches of all three levels is 4.5 s.

## What others do

- **Dota** ([Valve](https://developer.valvesoftware.com/wiki/Dota_Bot_Scripting)): easy bots wait 0.5 to 1 s before an ability and then use none for 6 s, medium ones 0.3 to 0.6 s and 3 s. Last hits are off by 0.4 and 0.2 s. Hard
  ones have only a delay of 0.1 to 0.2 s. Our rest after a button is that rule.
- **Heroes of the Storm** ([Blizzard](https://news.blizzard.com/en-us/heroes-of-the-storm/21033994/under-the-hood-ai)): the easier ones think less often. That is what we had, and it was not enough.
- **League** ([Riot](https://www.leagueoflegends.com/en-us/news/dev/dev-new-bot-ai-oh-my-coming-14-6/)): says that its bots should feel like a normal match, and gives no numbers.
- **On mistakes** ([Game Developer](https://www.gamedeveloper.com/programming/intelligent-mistakes-how-to-incorporate-stupidity-into-your-ai-code)): thinking less makes mistakes that no person makes. Better to think well and then do it a little wrong, and not
  always at the same moment. So here the head decides as before, and the hand spoils it.

## For T-071

Compare rule sets with `--skill exact`: mistakes only blur the picture. Of 60 matches each on relay-1.37, jinwoo, braum and kite on both sides:

| Skill | Half are over by | Ended by a core | First gate, half by | Takedowns |
|---|---:|---:|---:|---:|
| exact | 13:38 | 80% | 9:45 | 10.1 |
| strong | 13:56 | 68% | 9:44 | 11.0 |
| regular | 15:00 | 27% | 10:51 | 16.4 |
| beginner | 15:00 | 0% | 12:33 | 17.3 |

So the numbers of T-066, made with the old regular and strong ones, cannot be compared with new runs of the same names. Beginners never end a match before 15:00: a person who wants to win early has to do it himself.

## The Smith (T-124)

Bots used to walk past him: no claim in 1,200 matches. Now they fight for him.

| | Beginner | Regular | Strong |
|---|---|---|---|
| Thinks of him, and is ready for a strike | 35% | 60% | 85% |
| Sets out | 8 s after he came | when he comes | 8 s before |
| His guard at the strike is off by up to | 8 ticks | 6 ticks | 4 ticks |
| Shows the rams a road | no | yes | yes |

- **At most two go**, the nearest who are healthy, the one from the jungle first. Nobody below half his HP, and nobody when too few strikes are left for the seals. Who has sense also counts: foes seen in the pit in full, missing ones
  half, dead ones and those just seen elsewhere not at all.
- **At his strikes** the one with a guard ready stands in front, and the others where the line does not go. He turns the guard toward a foe he sees, so the blow flies back at that one. With no guard he steps off the line.
- **He kneels:** claim, but not while a foe can hit him. Who claims stands still, the other one stands between. A foe who claims is hit first, also by one against three: any hit ends it.
- For visits 3 and 4 (three and four rams) he lets his lane and a siege go. For the first two a fight comes first.
- What a bot is told of him is what everybody sees: seals and who claims, also in the fog. Where a hidden foe stands it does not know.

Measured on relay-1.42, 200 matches each, seeds 180000 to 180199, never used before. Before is the same with the bots of main. Two line-ups: jinwoo, braum, kite / three Jinwoos.

| | Beginner | Regular | Strong |
|---|---:|---:|---:|
| Claims a match, of four visits | 0.2 / 0.3 | 1.4 / 1.7 | 2.8 / 3.1 |
| Matches without a claim | 81% / 71% | 16% / 12% | 0% / 0% |
| Claims broken a match | 0.1 / 0.0 | 0.4 / 0.5 | 1.4 / 2.0 |
| Deaths in the pit a match | 0.0 / 0.0 | 0.2 / 0.2 | 0.3 / 0.7 |
| Who claimed first won | 62% / 67% | 57% / 53% | 53% / 47% |
| Half are over by, before | 15:00 / 15:00 | 15:00 / 15:00 | 14:12 / 15:00 |
| Half are over by, now | 15:00 / 15:00 | 15:00 / 15:00 | 13:13 / 14:00 |
| Ended by a core, before | 1% / 0% | 27% / 25% | 63% / 48% |
| Ended by a core, now | 2% / 3% | 40% / 37% | 70% / 63% |

- **He makes matches shorter and does not decide them.** Strong ones end about a minute sooner. Among good bots the first claim is worth a few points at most.
- **Strong bots get him three visits of four.** People may find that too much. `smithPercent` is the number to turn.
- **Neither side has an edge.** 240 matches (190000 to 190059, beginner and strong, both line-ups) were played again with the sides swapped, and each was the same match mirrored.
- **Lanes pay for it.** Regular bots in a lane have 46.6 last hits in 15 minutes, before 48.6 (400 matches each).
- The table for T-071 above is from before the Smith and from before T-110, so it has to be made again before it is used.

**The beginner is a little clumsier now, because of T-110 and not because of the Smith.** With levels and stats alive three average people won only 89 of 160 against him (56%), and 93 of 160 when the bots did not know the
Smith, on the same seeds. Two steady players won 127 of 200 with the bots of main, where `BotLevelTests.Beginner_can_be_beaten` asks for 65%. So he clicks beside people 56% of the time (before 50%), walks on too early 52% (45%) and misreads
a last hit by up to 150 HP (130). On seeds never used before three average people now win **154 of 240 (64%)**, two steady players 134 of 200, and regular beats him 193 of 200. T-097 had 73% on relay-1.37. T-112 and the items will
move it again.

**Found on the way.** A hero who was already walking when Braum's wall came up stood in front of it for its whole life. Now a bot goes along it. The order itself does not look for a new way, so a person has to click again.
