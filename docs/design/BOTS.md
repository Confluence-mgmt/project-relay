# Bots a person can beat

T-097, 23 December 2026. After R110: "This bot is the greatest player of all time. I haven't killed him once."

## What was wrong

The bots were slow to think and quick with the hand. A bot names its target, so every click hit. An order to attack holds by itself, so every blow landed. It pressed a button as soon as it was back. No
person does that. In the playtest (T-098) three average people won 2 of 40 against *beginner* bots. The same three with the hands of a machine won 31. So the hand was the difference, not the head.

## The four levels, as people

| Level | Who he is | What one sees |
|---|---|---|
| **Beginner** | In his first ten matches | Every second click on you lands beside you and is a step. He walks on before his blow has landed. Presses one button, looks what it did, and thinks of the next one 6 seconds later. Thinks he is stronger than he is, goes home with 20% HP, forgets the map. Does not stand around: while he waits he takes a step now and then |
| **Casual** | Has played some twenty matches | Nearly the beginner's hand, a little less often wrong. From 9:00 on he thinks of the map in four of ten half minutes and not in three. That is most of the difference |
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

## The level between (T-120)

After T-097 there was a wall: three average people won 73% against beginners and 2% against regular bots. **Casual** stands between. Measured with the Smith in play (relay-1.41, bots of T-124) on seeds that no level was set with:
people on 240 (140000 to 140239), bots against bots on 200 (140000 to 140199).

| | Beginner | Casual | Regular |
|---|---:|---:|---:|
| Three average people win | 66% | **52%** (124 of 240) | 2.5% |
| Kills for each death of those three | 1.4 | 1.3 | 0.9 |
| Wins against beginner | | 135 of 200 | 197 of 200 |
| Wins against regular | 0 of 200 | 15 of 200 | |

- Eight settings were tried on 1,200 other matches with people (seeds from 130000, 131000 and 132000 on). People won 8% to 59% of those. One between the two best was then written down once and measured once.
- 240 matches leave about 6 points of chance either way: 46% to 58%.
- He is nearer to the beginner than to the regular one. The levels are not evenly spaced for people: a little less forgetting of the map late in the match costs them more than a better hand.
- It is said with `--skill casual` in the tools and `--bots casual` on the dev server. The message of the server about wrong names still lists three. That file is not a bot's.

## The Smith (T-124)

Bots used to walk past him: no claim in 1,200 matches. Now they fight for him.

| | Beginner | Casual | Regular | Strong |
|---|---|---|---|---|
| Thinks of him, and is ready for a strike | 35% | 42% | 60% | 85% |
| Sets out | 8 s after he came | 6 s after | when he comes | 8 s before |
| His guard at the strike is off by up to | 8 ticks | 8 ticks | 6 ticks | 4 ticks |
| Shows the rams a road | no | no | yes | yes |

- **At most two go**, the nearest who are healthy, the one from the jungle first. Nobody below half his HP. Nobody when there is no time left for the seals. Who has sense counts: foes seen in the pit in full, missing ones half, dead ones
  and those just seen elsewhere not at all.
- **At his strikes** the one with a guard ready stands in front, and the others where the line does not go. He turns the guard toward a foe he sees, so the blow flies back at that one. With no guard he steps off the line.
- **He kneels:** claim, but not under the eyes of a foe who can hit him. Who claims stands still, the other one stands between. A foe who claims is hit first, also by one against three: any hit ends it.
- For visits 3 and 4 (three and four rams) he lets his lane and a siege go. For the first two a fight comes first.
- What a bot is told of him is what everybody sees: seals and who claims, also in the fog. Where a hidden foe stands it does not know.

Measured on relay-1.41, 200 matches each, seeds 150000 to 150199, never used before. Before is the same with the bots of T-097. Two line-ups: jinwoo, braum, kite / three Jinwoos.

| | Beginner | Casual | Regular | Strong |
|---|---:|---:|---:|---:|
| Claims a match, of four visits | 0.2 / 0.4 | 0.5 / 0.7 | 1.5 / 1.8 | 3.0 / 3.1 |
| Matches without a claim | 79% / 71% | 59% / 51% | 15% / 11% | 1% / 0% |
| Claims broken a match | 0.1 / 0.1 | 0.1 / 0.1 | 0.4 / 0.5 | 1.4 / 1.7 |
| Deaths in the pit a match | 0.0 / 0.0 | 0.0 / 0.1 | 0.2 / 0.4 | 0.5 / 0.8 |
| Who claimed first won | 64% / 64% | 60% / 67% | 55% / 48% | 55% / 53% |
| Half are over by, before | 15:00 / 15:00 | | 15:00 / 15:00 | 14:04 / 14:26 |
| Half are over by, now | 15:00 / 15:00 | 15:00 / 15:00 | 15:00 / 15:00 | 13:11 / 13:44 |
| Ended by a core, before | 0% / 2% | | 32% / 26% | 68% / 63% |
| Ended by a core, now | 1% / 4% | 3% / 5% | 44% / 36% | 69% / 68% |

- **The Smith does not decide a match.** The first claim is worth a few points at most among good bots. Among weak ones it is more likely the better team that gets there. That is no proof of what he is worth to people.
- **Strong bots get him nearly every time**, three visits of four. People may find that too much. `smithPercent` is the number to turn.
- **Both sides are equal.** Blue won 58% of the 400 beginner matches above. On 1,600 others (160000 to 160799) it was 49%, so that was chance.
- **Against people:** three average people won 66% against beginners here and 73% in T-097, on other seeds. The average player of the playtest does not know the Smith and never goes there. With the Smith switched off for the bots
  it was 59 of 80 and with him 55 of 80 on the same seeds, which is within chance.
- The table for T-071 above is from before the Smith, so it has to be made again before it is used.

**Found on the way.** A hero who was already walking when Braum's wall came up stood in front of it until it fell, for two seconds. Now a bot goes along it. For people the order behaves the same way: they have to click again.
