# Bots a person can beat

T-097, 23 December 2026. After R110: "This bot is the greatest player of all time. I haven't killed him once."

## What was wrong

The bots were slow to think and quick with the hand. A bot names its target, so every click hit. An order to attack holds by itself, so every blow landed. It pressed a button as soon as it was back. No
person does that. In the playtest (T-098) three average people won 2 of 40 against *beginner* bots. The same three with the hands of a machine won 31 of 40. So the hand was the difference, not the head.

## The three levels, as people

| Level | Who he is | What one sees |
|---|---|---|
| **Beginner** | In his first ten matches | Every second click on you lands beside you and is a step. He walks on before his blow has landed. Presses one button, looks what it did, and thinks of the next one 6 seconds later. Thinks he is stronger than he is, goes home with 20% HP, forgets the map. Does not stand around: while he waits he takes a step now and then |
| **Regular** | Plays now and then | The same mistakes, less often: 40% beside, 4 s between two buttons. Late in the match he goes with the others to end it |
| **Strong** | Plays every evening | Misses 3 clicks in 10, 2.5 s between two buttons, guards a kick that he sees from afar |
| *Exact* | Nobody. Only for tools and tests | No mistakes of the hand. This was "strong" until now. `relay-tools match --skill exact` |

The hero, gold, sight and rules are the same for all. A better level makes every mistake less often and none more often (a test holds that).

## Measured

On relay-1.36. The average player is that of `docs/design/PLAYTEST.md`.

| | Beginner | Regular | Strong |
|---|---:|---:|---:|
| Three average people win, of 40 (before: 2, 0, 0) | **36** | 2 | 0 |
| Kills for each death of those three (before: about 0.4, 0.2, 0.1) | **1.3** | 0.9 | 0.4 |
| The same three with a machine's hands win, of 40 | 39 | 14 | 3 |
| One average Jinwoo among bots, kills to deaths | 10.9 to 5.5 | 8.5 to 5.7 | 5.8 to 7.6 |
| The same with Braum / Kite | 2.7 to 5.8 / 2.7 to 10.0 | 1.4 to 7.4 / 2.2 to 11.2 | 0.5 to 8.2 / 1.2 to 12.0 |
| Two steady players (a test, very simple) and a beginner against three, of 200 | 160 | | |
| Beats the level below, of 200 | | 194 | 181 |

- Against regular bots three average people fight almost as equals and still lose the match. That is the end of the match: bots go together from 9:00 on, and the simple head of the average player never does.
- With Braum and Kite the average player still dies more often than he kills, also against beginners. His head plays them badly (Kite walks into fists), so this says little about people. It is the first thing to ask
  Michael in the big test.

**One number is outside the ticket.** Neighbouring levels should win 75 to 90 of 100. Strong against regular does, regular against beginner is far above. Twenty settings were tried. Whenever the beginner held
regular bots to 90, average people won only about half of their matches against him. His being beatable comes first (R110).

## What others do

- **Dota** ([Valve](https://developer.valvesoftware.com/wiki/Dota_Bot_Scripting)): easy bots wait 0.5 to 1 s before an ability and then use none for 6 s, medium ones 0.3 to 0.6 s and 3 s. Last hits are off by 0.4 and 0.2 s. Hard
  ones have only a delay of 0.1 to 0.2 s. Our rest after a button is that rule.
- **Heroes of the Storm** ([Blizzard](https://news.blizzard.com/en-us/heroes-of-the-storm/21033994/under-the-hood-ai)): the easier ones think less often. That is what we had, and it was not enough.
- **League** ([Riot](https://www.leagueoflegends.com/en-us/news/dev/dev-new-bot-ai-oh-my-coming-14-6/)): says that its bots should feel like a normal match, and gives no numbers.
- **On mistakes** ([Game Developer](https://www.gamedeveloper.com/programming/intelligent-mistakes-how-to-incorporate-stupidity-into-your-ai-code)): thinking less makes mistakes that no person makes. Better to think well and then do it a little wrong, and not
  always at the same moment. So here the head decides as before, and the hand spoils it.

## For T-071

Compare rule sets with `--skill exact`: mistakes only blur the picture. Of 60 matches each, jinwoo, braum and kite on both sides:

| Skill | Half are over by | Ended by a core | First gate, half by | Takedowns |
|---|---:|---:|---:|---:|
| exact | 13:14 | 75% | 9:43 | 11.5 |
| strong | 14:33 | 60% | 10:08 | 14.5 |
| regular | 15:00 | 30% | 10:52 | 16.8 |
| beginner | 15:00 | 0% | 12:54 | 17.0 |

So the numbers of T-066, made with the old regular and strong ones, cannot be compared with new runs of the same names. Beginners never end a match before 15:00: a person who wants to win early has to do it himself.
