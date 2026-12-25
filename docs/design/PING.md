# What ping we build for

## For Michael, in plain words

**What we build for.** Your numbers hold up. Riot wants 15 to 60 ms for League and VALORANT on the PC. Battlerite, the game closest to ours,
would have liked under 50 ms for everyone but had to work up to 150, and Riot's phone game allows 180. So the game is tuned for **10 to 80 ms**. Your own hero must feel instant there. Up to 140 ms it stays playable, but we no longer tune for it.

**Who wins when one player lags?** We let two equal bots fight thousands of duels, one on a good line (20 ms) and one on a worse line.
With human-like hands, the player at 80 ms wins 45 of 100 fights, at 120 ms 43 and at 200 ms 41. So lag costs a little and is no advantage.
One exception: two robots with perfect reflexes, both on the same fixed beat, did better at 50 ms than at 20. With human hands that is gone.
Your friend at 60 ms loses almost nothing.

**What about lag cheats?** A "lag switch" is a button that cuts your own line for a moment. In shooters it can pay, because the server
goes back in time to be fair to the laggy player. Ours never goes back in time: what reaches the server late, happens late. We tried
ten kinds of switch. None won more fights, eight of the ten lost clearly more, and the hero of the other player did not jump any more than usual.

**What changes.**
1. Your hero still hops about once a minute of fighting at 80 ms. Most hops are short: a dash that began one step earlier or later on the
   server. We will let the short ones glide instead. That is the "jump" that got worse at 140 ms. The mistake behind them stays, so we go on counting it.
2. Everything a player should be able to block by looking gets 0.4 seconds of warning as a minimum. For quick hands that is just enough at 80 ms.
   Most attacks should give more.
3. You see your ping. Above 100 ms you get a small sign, above 140 ms a warning before you queue. Nobody is thrown out of a match for ping.
4. Servers go where the players are. That does more than any trick in the code.

Nothing is slowed down for the others because somebody lags.

## What the studios do

Everything was read on 22 December 2026. "Second hand" means a report about the makers, not their own page.

### Which ping they design for

| Game | What they say | Source |
|---|---|---|
| VALORANT | 35 ms for 70% of players was the goal, with most others at 60 ms or less | [Riot](https://www.riotgames.com/en/news/peeking-valorants-netcode), [interview](https://pcgamer.com/valorant-peekers-advantage-interview) |
| League | Best below 15 ms, and still good around 60 ms on average | [Riot](https://www.riotgames.com/en/news/leveling-networking-multi-game-future) |
| League, professionals in different cities | Everyone was brought to the same 35 ms. From about 40 ms they notice it | [Riot](https://lolesports.com/en-US/news/riot-games-tech-blog-artificial-latency-for-remote-competitors) |
| League, North America | The server moved to Chicago so that most would be under 80 ms | second hand, [Kotaku](https://kotaku.com/league-of-legends-new-ping-times-are-amazing-1727282458) |
| Wild Rift (phones) | 180 ms or less | [Riot](https://support.riotgames.com/de-de/wild-rift/performance/maximum-recommended-latency) |
| Battlerite, the closest to us | Must work up to 150 ms. Under 50 ms would be ideal | [Stunlock](https://blog.stunlock.com/dev-blog-008/) |
| Dota 2 | A steadier delay for players under 100 ms, July 2021 | second hand, [win.gg](https://win.gg/news/valve-asks-fans-for-help-in-fixing-dota-2s-lag-problems/) |

**How many players have which ping:** for League, Dota 2 and Deadlock, not found. The VALORANT number above is a goal, not a count. The only measured
one is from [one network in Sydney, 2021](https://www2.ee.unsw.edu.au/~hhabibi/pubs/conf/22pam.pdf), over ten games: about 82% of sessions stayed in the country, at 20 ms or
less, and most of the rest were at 100 to 200 ms. That fits "10 to 80 for most, 100 and more now and then", but it is one place.

### What is shown before the server answers

- **Battlerite:** only your own movement. The server decides movement, casts and what a shot hits ([Stunlock](https://blog.stunlock.com/dev-blog-008/)).
- **Overwatch:** movement, abilities and shots, but never damage ([translated notes of the makers' talk](https://juejin.cn/post/6844903635864780813), second hand).
- **Rocket League:** the ball and all cars. Inputs wait in a short queue on the server, and each one waiting costs about 8 ms
  ([a Psyonix developer](https://devtrackers.gg/rocket-league/p/bb42f194-rocket-league-netcode-question-is-your-local-client-constantly-extrapolating-the-ball-other-players)).
- **Fighting games:** 2XKO holds every input for three frames, online and offline, and hides the rest by rolling back ([Riot](https://2xko.riotgames.com/en-us/news/dev/how-2xko-handles-online-play/)).
- **The principle:** the client may guess, the server is right, and the client replays its inputs on top of the correction ([Gaffer on Games](https://gafferongames.com/post/what_every_programmer_needs_to_know_about_game_networking/)).
- **League and Dota 2:** whether your own champion's steps are predicted, not found from Riot or Valve. For League only that some
  [spell effects are](https://technology.riotgames.com/node/135).

We do what Battlerite does, plus the start of a windup or cast.

### Going back in time for the laggy player

- Shooters do it. Source keeps [one second](https://developer.valvesoftware.com/wiki/Lag_compensation) of past places. Valve's paper on it calls it a trade: the laggy player can aim normally, and the other one is
  sometimes [hit behind a corner](https://developer.valvesoftware.com/wiki/Latency_Compensating_Methods_in_Client/Server_In-game_Protocol_Design_and_Optimization). Even there, flying shots are left out.
- They limit it more and more. VALORANT cut its limit [from 200 to 140 ms](https://playvalorant.com/en-us/news/game-updates/valorant-patch-notes-6-02/) in February 2023, for the good of those who play against high ping.
- **A MOBA that does it: not found.** A statement by Riot or Valve that League and Dota 2 do not: also not found. Battlerite's page describes a server that
  alone decides hits, and the visible misses that this brings.

### Dashes, stuns and blocks

- **Overwatch:** the attacker is usually right, except when the victim used a defensive ability. Above about 220 ms hits are no longer shown in advance
  (the same notes, and [Edgegap's summary](https://edgegap.com/blog/game-backend-deep-dive-overwatch-2016-netcode-architecture-rollback), both second hand).
- **For Honor:** [33 ms of extra delay on attacks and none on parries](https://www.ubisoft.com/en-us/game/for-honor/news-updates/4qgcoZf3m61lpWD8GlN4JO/input-delay-in-for-honor), so that the defender sees more of the attack. They dropped a system whose delay changed
  from time to time, because players could not learn it.
- **Rematch:** moved every tackle to the server, so that one player's line does not decide for the others, and rejected a delay that depends on ping
  ([report on the makers' blog](https://mixed-news.com/en/rematch-netcode-2-0-server-initiated-hits-50ms-input-delay/), second hand).
- **Deadlock:** players complain about parries, and an answer from Valve was not found.

The lesson for us: help the defender with a **longer warning for everybody**, not with a different rule for each ping. SPEC section 21 already says so.

### Lag switches and what happens above the limit

- A server that repeats the last input instead of waiting takes most of the point away. 2XKO is [trying that](https://2xko.riotgames.com/en-us/news/dev/how-2xko-handles-online-play/) against lag switches.
- VALORANT names lag switches as [one cause](https://playvalorant.com/en-us/news/game-updates/04-on-peeker-s-advantage-ranked) of unfair peeks, and warns and penalises players who often lose the connection. A block on queueing for
  high ping was [discussed](https://www.sportskeeda.com/valorant/valorant-devs-planning-restrict-players-connection-issues-queue-matchmaking), without a promise (second hand). A fixed ping at which a big studio throws players out: not found.
- With unequal lines and no help, the player with the shorter line has the edge ([WPI, 2026](https://web.cs.wpi.edu/~claypool/papers/adaptive-fdg-26/paper.pdf)). The paper evens it out by delaying the better line. We do not (R90).

### Regions

Riot runs its own network and listed League servers in [nine cities](https://www.riotgames.com/en/news/leveling-networking-multi-game-future). We cannot, but Steam's relay network can tell each client its
[ping to every data centre](https://partner.steamgames.com/doc/features/multiplayer/steamdatagramrelay), and our matchmaker may choose by that.

## What we measured in our own game

The real server, two real clients, a pretend line, Jinwoo against Jinwoo with all buttons, main at `aa8ab41` (with T-065). More than 500,000 duels of about 20 s, with
Dragon Kick from the start.
Each player is blue in half of them.

**What the bot sees.** It hears of attacks and skills 190 to 310 ms late, like a person. Places and HP it sees without that delay, which a person does not.

**Two kinds of bot.** The even one acts on the first possible tick, always. The uneven one lets 0 to 300 ms pass between its own ideas,
except in the 2 s after it notices a skill of the other one, when it times its answer. People are uneven, so those numbers lead here. **How exact:** ±1.3 points on a win rate, but equal lines came out between 48.1 and 51.8, so less than 2 points means nothing.

### Unequal lines: who gains?

Wins of the player with the longer line, in percent of decided duels. 50 is fair. HP is what he has left minus what the other has left.

| Longer line | Against | Uneven bot | HP | Even bot |
|---|---|---|---|---|
| 50 ms | 20 ms | 48.2 | -0.8% | 40.1 |
| 80 ms | 20 ms | 45.2 | -3.0% | 35.7 |
| 100 ms | 20 ms | 43.9 | -4.2% | 37.7 |
| 120 ms | 20 ms | 43.4 | -4.6% | 34.9 |
| 140 ms | 20 ms | 43.2 | -4.8% | 33.3 |
| 200 ms | 20 ms | 40.5 | -6.8% | 43.2 |
| 80 ms | 10 ms | 44.8 | -3.1% | 35.9 |
| 120 ms | 60 ms | 46.5 | -2.6% | 41.0 |

Against 30 ms the uneven bot gives a smooth line: 40 ms 49.6, 50 ms 48.8, 60 ms 48.0, 70 ms 46.9, 80 ms 45.7, 90 ms 45.1, 100 ms 43.7, 150 ms 43.8.

All of these lines lost no packets. The review played it again with new seeds: 43.8 at 120 ms. With a worse line against a clean one of 20 ms it is a little lower still:
42.8 at 120 ms with 2% loss, and 39.7 with 5% loss and up to 60 ms of extra delay.

- **Why he loses:** he lands the first punch less often (at 120 ms against 20 ms in 36% of the fights), and whoever lands it wins about 64%. His guards work as well as the other's.
- **The other one notices nothing.** At 20 ms his hero snaps 0.14 to 0.18 times a minute, whether the foe is at 20 or at 200 ms.
- **The exceptions.** With even bots that react in 0 ms, 50 ms beat 20 ms with 57 to 43, twice with other seeds. An even bot with 150 ms of reaction won 53.5 at 80 ms.
  Both are gone as soon as the bot is uneven (48.7 and 47.6). It hangs on the fixed beat of two equal robots: a guard breaks off the own punch, and each robot
  guards exactly 3 ticks before the hit. Without guards it is 50.1, with a guard 1 tick before the hit 43.4, and with up to 100 ms of wobble 47.6. Traced below.

### Why two robots did better at 50 ms (T-084)

It is not the lag but being **one tick later** than an identical robot, and a robot that simply waits gets the same on an equal line. The clearest piece is a rule of the
guard. Tick by tick, from one duel with punches and guards only (near 20 ms, far 50 ms):

| Tick | What happens |
|---|---|
| 370 | Both start a punch, as robots on one beat do |
| 372 | The near one has seen it first and guards, on the ticks 372 to 377. That breaks off his own punch, and he starts a new one at once |
| 373 | The far one does the same one tick later. His guard is open on the ticks 373 to 378 |
| 378 | The near one's new punch lands on the last tick of the far one's guard: **blocked**, and it gives the far one 10% more damage |
| 379 | The far one's new punch lands two ticks after the near one's guard has closed: **hit** |

A guard is open for 6 ticks and a punch takes 6 ticks, so when both guard, **the later one wins**, by 1 to 5 ticks. Seeing a little later is one way to be later.

- **Waiting does the same without lag.** With punches and guards only, the longer line wins 73 of 100. With both at 20 ms, the robot that guards one tick later wins 71, two ticks 64,
  and three ticks 27, because then he is often too late.
- **In the whole game it is the skills.** Guarding a tick later alone brings nothing there (48), holding every skill back by one tick does: 55.5, against 57 for the longer line.
  Of two Hundred Fists that start within 10 ticks, starting second ends about 50 HP better than starting first, for either player. We did not reduce that part to a single rule.
- **It needs two robots on the same beat.** With a new idea every 3 ticks 54, every 4 ticks 57, but every 1, 2, 5, 6 or 7 ticks 47 to 51, and at random times 47 to 49.
- **It needs guards.** Without them 50. With only punches and guards, 6 ticks of wobble on the guard turn 73 into 42.
- **It is not** who is worked out first (blue wins 49 in both cases), nor the kept presses (54 without the buffer), nor how packets fall between two ticks (the edge
  rises and falls smoothly from 30 to 80 ms, highest at 55), nor one direction of the line (30 ms more on the way up or on the way down: 55 each).

**Can a script use it? Not by lagging.** A punch shows itself for 200 ms, so only another machine guards it on sight. Against the bot with human hands the robot does best on
the good line: 40.9 at 20 ms, 39.7 at 55 ms, 37.1 at 80 ms, 33.9 at 120 ms, and waiting 1 to 3 ticks brings him nothing either. So no rule changes and there is no ticket.
That a machine can guard every punch is a matter for cheat detection, whatever its ping.

### Every pair of heroes (T-084)

`relay-tools ping` with Jinwoo, Braum and Kite, all nine pairs, 1,000 duels for each pair and row, uneven bot, the other one always at 20 ms, with the longer reach of the
punches (T-082). The bot is a new one that can play any hero. Heroes are not equally strong, so this is how many more of 100 duels he wins than the same pair on equal lines (±1.2).

| Longer line | Gain | Switch holds | Gain |
|---|---|---|---|
| 50 ms | -2.4 | what he sends, 0.3 s of 2 / 0.8 s of 4 | -3.6 / -8.4 |
| 80 ms | -4.9 | what he receives, the same | -2.2 / -4.5 |
| 120 ms | -6.6 | both, the same | -4.6 / -8.1 |
| 200 ms | -8.6 | what he sends / both, at his own skill | -0.3 / -0.3 |
| | | what he sends / both, at a skill of the other | -1.5 / -2.1 |

The nine pairs, the one with the longer line first:

| Pair | 50 ms | 80 ms | 120 ms | 200 ms |
|---|---|---|---|---|
| Jinwoo against Jinwoo | -0.6 | -3.7 | -5.3 | -9.5 |
| Jinwoo against Braum | -11.3 | -15.3 | -18.8 | -20.8 |
| Jinwoo against Kite | -0.7 | -1.6 | -5.5 | -4.8 |
| Braum against Jinwoo | +0.8 | +0.1 | +0.4 | +0.1 |
| Braum against Braum | -10.3 | -22.4 | -26.2 | -31.9 |
| Braum against Kite | -1.5 | -0.8 | +0.1 | +1.9 |
| Kite against Jinwoo | -0.7 | -1.3 | -1.9 | -0.6 |
| Kite against Braum | +1.2 | -1.2 | -2.0 | -2.6 |
| Kite against Kite | +1.8 | +2.5 | -0.4 | -9.5 |

- **No single pair gains** more than chance explains (±1.2 to ±4.3 for a single pair). The command now fails for one pair too: more than 2 points and more than three standard errors.
- **The highest were switches that hold when Jinwoo starts Q or R:** +5.3 ±3.8 for Braum and +4.8 ±4.3 for Jinwoo with both directions held. Played again with new seeds and 8,000
  duels: +1.2 ±1.4 and +0.9 ±1.5. The highest of those six rows was then Braum with only what he sends held, +1.8 ±1.4. Under our 2 points, but the one to watch.
- **Against Braum lag costs the most.** His bash shows itself for 300 ms. With a line of 20 or 30 ms the quickest reactions of the bot still block it, at 80 ms they do not: in 80 duels
  of Braum against Braum there were 102 guards at 30 ms, nearly all against the bash, 3 at 80 ms and none at 140. That is no fault of the line, but a warning too short to look at
  (see below).

**Errors and guards on equal lines.** Errors and corrections are counted against the same hero, as in the limits below. Guards are counted against all three heroes,
because Braum against Braum has nothing at 80 ms that can be blocked by looking.

| Ping | Hero | Errors of 0.5 m and more, a minute | the same against all three | 95% of corrections | Guards that block |
|---|---|---|---|---|---|
| 30 ms | Jinwoo / Braum / Kite | 0.22 / 0.10 / 0.06 | 0.27 / 0.07 / 0.10 | 421 / 333 / 359 mm | 91 / 94 / 92% |
| 80 ms | Jinwoo / Braum / Kite | 1.08 / 1.15 / 0.84 | 1.33 / 1.00 / 0.55 | 460 / 513 / 474 mm | 89 / 91 / 92% |
| 140 ms | Jinwoo / Braum / Kite | 3.74 / 2.61 / 2.04 | 3.68 / 2.53 / 1.51 | 778 / 708 / 780 mm | 85 / 92 / 90% |
| 200 ms | Jinwoo / Braum / Kite | 5.49 / 2.59 / 3.22 | 5.10 / 3.60 / 2.38 | 1,097 / 717 / 1,097 mm | 84 / 92 / 92% |

- **With the block and the fast kick of T-092** Jinwoo has 0.28, 1.34 and 3.31 such errors a minute at 30, 80 and 140 ms (before, by the same count, 0.28, 0.96 and 3.18), and 95, 90 and 88% of his blocks stop something. Within the limits, but the
  faster leap costs a third more at 80 ms.
- **With T-103, where a press waits through his own cast,** errors stay as they were: 0.28, 1.34 and 3.66 a minute for Jinwoo at 30, 80 and 140 ms, against 0.26, 1.23 and 3.64 before (250 duels
  for each two heroes). Kite's guards that block something fall from 91, 93 and 94% to 85, 83 and 79%: one pressed in her own cast used to be refused and now comes when the cast is over, often too late for its 0.2 s.
- **With T-116, where a dash starts on time,** there are fewer: see the table right below.
- **All three heroes are within the limits, for errors and for guards,** and the check holds all three to both.
- **An earlier version of this page had guards of 63, 11 and 38% for Braum** at 30, 80 and 140 ms, against himself. That was the bot, not the game. Traced guard by guard: the server opened
  each guard on the tick the order arrived, but the bot believed his orders take 2 or 3 ticks when at 80 ms they take 4. He tried to block a bash that he could
  no longer reach, and was 1 or 2 ticks late in 28 of 29 guards at 80 ms. Now he goes by the tick his own hero is drawn at, as a person does without thinking, and that is the true tick
  in about 85 of 100 guards and one off in nearly all others. He also follows the distance until a shot leaves: before, he guarded against arrows and dragons up to 3 ticks late when both walked
  toward each other. No rule and nothing in the client had to change.

**The check** plays a short version every time, 30 to 50 s on GitHub: `PingTests`. It sees only large edges, about 8 points of HP and more. After a change to guards, casts, the
client or the server, run the long one, 1,000 duels for each row and about 35 minutes on GitHub's machine:
`dotnet run --project Tools/Relay.Tools -c Debug -p:Optimize=true -- ping --long`

It finds a gain of 3 points on average, or about 10 for one pair. Repeat an alarm with another seed before believing it.

### A dash that starts on time (T-116)

A dash that the client begins one tick later than the server is one step off, 643 mm. Two reasons, both in the client, none in the rules:

1. **The first order of a match went out at once** and not with its tick. The server carried it out a tick earlier than the client. T-103 saw only this one, because each of its tests presses a single button. In a match it happens once for each player.
2. **The client aimed at the edge of a tick.** An order that comes in right when a tick of the server begins is carried out a tick earlier or later by the smallest accident. Now the client aims at the middle, and it learns better where that is: every answer
   says between which two ticks the order came in, and up to 24 answers together leave little room.

Equal lines, 500 duels for each two heroes, for each player and minute, "before" is T-103. Both were played before Braum got his held block and his Rampart (T-086):

| Ping | Hero | Corrections | 95% up to | Errors of 0.5 m and more | Guards that block |
|---|---|---|---|---|---|
| 30 ms | Jinwoo | 20.0, now **16.0** | 416, now **275 mm** | 0.29, now **0.05** | 93, now 93% |
| 30 ms | Braum | 15.7, now 12.7 | 333, now 275 mm | 0.07, now 0.03 | 94, now 93% |
| 30 ms | Kite | 17.1, now 13.4 | 359, now 227 mm | 0.01, now 0.00 | 86, now 86% |
| 80 ms | Jinwoo | 26.7, now **22.0** | 522, now **471 mm** | 1.44, now **0.98** | 90, now 92% |
| 80 ms | Braum | 23.0, now 19.8 | 477, now 469 mm | 1.02, now 0.86 | 87, now 87% |
| 80 ms | Kite | 22.5, now 19.6 | 459, now 417 mm | 0.77, now 0.71 | 83, now 84% |
| 140 ms | Jinwoo | 32.3, now 28.2 | 811, now 803 mm | 3.76, now 3.46 | 85, now 87% |
| 140 ms | Braum | 32.7, now 29.1 | 711, now 713 mm | 2.96, now 2.89 | 87, now 86% |
| 140 ms | Kite | 24.0, now 21.6 | 746, now 750 mm | 1.76, now 1.79 | 81, now 82% |

- **On a steady line** E and R begin on the server's tick in 95 to 100 of 100 presses, out of standing, walking and a windup, once the server has answered a few orders. At 40 pictures a second it takes about ten orders, and at 30 only 73 to 88 of 100 are right. The very first order of a match: 92 of 100 with 200 pictures a second, 78 to 87 with 60, because
  all that is known by then is how long the join took, and that waited at the server for up to a tick.
- **What is left at 80 and 140 ms** comes from the line itself, which here takes up to a tenth of its ping longer now and then and loses 1 to 2% of the packets, and from what the other player does in the meantime.
- **On an uneven line** the middle between the answers is taken, as long as they contradict each other by no more than 25 ms. By more, the line has changed, and the old answers are dropped. Orders on the server's tick, 60 pictures a second, 1% loss:

  | A packet takes longer by up to | Before | Now |
  |---|---|---|
  | 25 ms | 87% | 88% |
  | 30 ms | 84% | 84% |
  | 40 ms | 74% | 72% |
  | 60 ms | 57% | 56% |

  Up to 20 ms the new clock is better, and from 40 ms on a little worse.
- **At 30 pictures a second the first order of a match got worse:** 61 to 70 of 100 were on time before, now 30 to 40. After a few orders it is the other way round.
- **Nobody gains by it:** played again with 200 duels for each row, longer lines and lag switches still lose or change nothing.

### A dash that never came (T-145)

E pressed one tick before it was back: the server refused, the client dashed all the same and was put back, by up to 3.9 m at 140 ms. The snapshot only says that a press was read on one of two ticks, and on the later one it would have
been in time. The refusal says it clearly, but it usually comes before the snapshot, and the client forgot it because nothing waited yet. Now it remembers. A refusal that is lost and comes late still leaves such a guess for a moment.

200 random matches on a clean line, 40 presses each, three heroes at 30, 80 and 140 ms: no correction of 0.5 m or more, before two, of 730 and 720 mm. With 90 presses each there are two, 554 and 550 mm at 140 ms, in one match: he walks into somebody who stands still and pushes him along. The client takes the pushed one for somebody who
walks on, and so he gets ahead himself. That is a guess about the other player and no refused press. It is left as it is.

### Lag switches

Both at 30 ms, one of them has the switch. Uneven bot. Without a switch: 50.2.

| The switch holds back | What he sends | What he receives | Both |
|---|---|---|---|
| 300 ms, every 2 s | 41.9 | 46.1 | 44.2 |
| 800 ms, every 4 s | 34.7 | 38.5 | 36.5 |
| 400 ms, when he starts Q or R | 50.2 | not tried | 50.5 |
| 400 ms, when the other starts Q or R | 34.1 | not tried | 41.3 |

Bots with 0 ms of reaction give the same picture: 34 to 50, never more. The other player's snaps stay at 0.2 a minute in every row.
A line that loses everything for 60, 100, 150, 250 or 500 ms every 2 s wins 46.0, 45.6, 43.5, 41.8 and 35.0 (even bot, 48 to 49 without). Even then at most 0.2% of the
orders never arrive, because the client repeats the last ones until there are new ones.

### Corrections, snaps and guards

Both players on the same line, extra delay up to a tenth of the ping each way, loss 0% up to 30 ms, 1% up to 80 ms and 2% above. Uneven bot, for each minute of fighting.

| Ping | Corrections | Half up to | 95% up to | Snaps (0.5 m and more) | of these over 1.3 m | Guards that block |
|---|---|---|---|---|---|---|
| 10 ms | 16 | 18 mm | 458 mm | 0.2 | 0.08 | 87% |
| 30 ms | 18 | 11 mm | 398 mm | 0.2 | 0.05 | 90% |
| 50 ms | 22 | 12 mm | 459 mm | 0.6 | 0.08 | 90% |
| 80 ms | 27 | 12 mm | 460 mm | 1.1 | 0.15 | 90% |
| 100 ms | 31 | 18 mm | 593 mm | 2.2 | 0.18 | 91% |
| 140 ms | 36 | 25 mm | 761 mm | 3.6 | 0.20 | 87% |
| 200 ms | 40 | 33 mm | 1,083 mm | 5.4 | 0.86 | 82% |

- **The snap line is too low for our dashes.** Phantom Step covers 643 mm in one tick. If the server starts it one tick earlier or later than the client,
  the error is 643 mm, and we snap from 500 mm. At 80 to 140 ms 85 to 95% of all snaps are smaller than two such steps (1.3 m).
- **T-065 helped.** Even bot, before and after: at 80 ms 44 and 26 corrections and 0.7 and 0.5 snaps a minute, at 140 ms 56 and 35 corrections and 3.5 and 2.7 snaps.
- **Loss changes the corrections little.** From 0 to 3%, the same for both players, the snaps a minute go from 0.07 to 0.32 at 30 ms, from 0.5 to 0.7 at 80 ms and from 2.5 to 2.8 at 140 ms. This says nothing about
  who wins when only one of them loses packets: that is under the first table.
- **Guards pass the gate of SPEC section 21.** Players far away do not systematically lose their perfect guards.

### What can still be blocked by looking

Calculated, not played: warning minus 250 ms for the person (our assumption, see the rules below), minus the ping, minus 33 ms, because a press waits for the next tick here and there (67 ms at worst).

| Attack | Warning | Left at 20 ms | at 80 ms | at 120 ms | at 200 ms |
|---|---|---|---|---|---|
| Jinwoo's punch, Braum's Sweep | 200 ms | no | no | no | no |
| Braum's bash | 300 ms | no | no | no | no |
| Braum's Shoulder from its full 4 m | 400 ms | 97 ms | 37 ms | no | no |
| Bite and bolt of a camp (R82) | 500 ms | 197 ms | 137 ms | 97 ms | 17 ms |
| Kite's Rail, without the flight | 800 ms | 497 ms | 437 ms | 397 ms | 317 ms |
| Jinwoo's dragon since T-092 (R108), without the flight | 400 ms | 97 ms | 37 ms | no | no |
| The same from 8 m, with the leap and the flight | 633 ms | 330 ms | 270 ms | 230 ms | 150 ms |
| Jinwoo's cross | 1,600 ms | 1,297 ms | 1,237 ms | 1,197 ms | 1,117 ms |

## What we decide

### Rules

1. **No going back in time.** An order counts on the first tick after it arrives, for everyone. Never for guards either.
2. **No waiting for anyone, and no delay added to the better line.**
3. **12 ticks (400 ms) of warning is the minimum for anything answerable.** 250 ms for the person, 80 ms of ping and 67 ms of waiting at worst make 397 ms, so nothing
   is left over. The 250 ms are our assumption. Measured are about [200 ms](https://www.blurbusters.com/human-reflex-part1-input-lag-and-the-limits-of-human-reaction-time) for a simple reaction and
   [325 to 350 ms](https://web.cs.wpi.edu/~claypool/papers/reaction-time/paper.pdf) for players in general; choosing between two answers adds about half again. So 12 ticks suit quick hands only, 15 an average player who knows what is coming, and about 20 whoever still has to choose. Big hits should give 15 to 20.
   Anything shorter than 12 is meant to be guessed, and its ticket says so.
4. **What is predicted stays as it is:** own steps, dash, windup and the start of a cast. Never a hit, a block, HP, a stun or a kill.

### Limits for each band

Measured as in the table above, with the uneven bot. They hold for each hero: errors and corrections against himself, guards against all heroes together. An error is every correction of 0.5 m or more, **whether it is then shown as a hop or as a glide**. So ticket B cannot
make these numbers better by giving hops another name. Limits leave room over what we measured, so that a red test means something.

| Band | Promise | Errors of 0.5 m and more, a minute | Of these hops that are seen, after ticket B | 95% of corrections | Guards that block |
|---|---|---|---|---|---|
| 10 to 80 ms | Tuned. A failure blocks the merge | 1.5 | 0.25 | 550 mm | 80% |
| 81 to 140 ms | Playable. A failure blocks the merge | 4.5 | 0.4 | 900 mm | 75% |
| 141 to 200 ms | Works. Printed, never tuned for | no limit | no limit | no limit | no limit |

And two rules on fairness, also tests, both with the uneven bot (250 ms of reaction, up to 300 ms between ideas): the longer line never wins more than 52 of 100, and no lag
switch does either.

### Above the band

| Ping | Before the match | In the match |
|---|---|---|
| up to 100 ms | Nothing | Number in the corner |
| 101 to 140 ms | Other regions are offered if one is better | Yellow sign |
| above 140 ms | A warning that has to be accepted, and no ranked matches once there are any | Red sign. Nobody is removed for ping |

- 140 ms is our choice. It is close to what Battlerite had to support and to VALORANT's limit. No studio publishes a rule like ours.
- **Suspected switches are written down, not punished.** For each seat the server notes the usual ping, its swings and every silence over 200 ms. Bad Wi-Fi looks the
  same, and a switch brings nothing, so an automatic penalty would hit mostly honest players.
- Leaving is another matter: SPEC section 22 covers it.

### Regions

1. The first tests use one region, chosen from the measured ping of the invited players (SPEC section 22).
2. The matchmaker puts six players where the worst ping is lowest: under 80 ms at first, up to 100 ms after a while, up to 140 ms only for those who accepted the warning.
3. Goal: 9 of 10 seats under 80 ms and 7 of 10 under 50 ms. When a group large enough for its own queue stays above 80 ms, it gets the next region.
   Central North America and western Europe are the likely first two. A guess, until we have players. Every region costs money, so Michael decides.

## Proposed tickets

| | What | Files | Proof |
|---|---|---|---|
| A | **`relay-tools ping`.** Done with T-084 | `Tools/Relay.Tools/Ping/**`, `Tests/Relay.Tools.Tests/Ping/**` | `PingTests` |
| B | **Small hops glide.** Errors under 0.5 m stay at 100 ms. From 0.5 to 1.3 m they glide for 200 ms, larger ones snap. A new error is added to what is still left of the last one, so the **sum** may never be over 1.3 m either: beyond that it snaps. Every error of 0.5 m and more is still counted. Changes `OwnHero.SnapMm` and SPEC section 21 | `Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs`, `Tests/Relay.Client.Tests/**` | `PredictionTests.One_step_of_a_dash_glides`, `PredictionTests.Never_drawn_further_off_than`, then the limits above. Michael looks at a short film of both |
| C | **Twelve ticks at least.** Each ability says whether it can be answered by looking, and the matrix fails if the warning is shorter. Shoulder counts from its full reach only | `Tools/Relay.Tools/Matrix/**`, `Tests/Relay.Tools.Tests/Matrix/**` | `MatrixTests.Answerable_means_twelve_ticks` |
| D | **Show and note the line.** Number and sign in the corner, notes for each seat on the server | `Server/Relay.Server/**`, the match screen in Unity | `LineNotesTests.Swings_and_silences`, `MatchScreenTests.Ping_and_sign` |
| E | **Match by ping.** The table above and Steam's ping to each data centre. With the matchmaking tickets | later | `MatchmakerTests.Lowest_worst_ping` |

A is done, B is next. SPEC case T17 (six players at 140 ms and 2% loss) stays: it proves that nothing breaks, not how it feels.

## What a guess leaves behind (T-144)

Unity's garbage collector turns what every tick throws away into small hitches. Measured in a fight of six on the whole map, 60 s after the first 20 s, with the memory
tricks of .NET turned off that Unity does not have (`DOTNET_JitObjectStackAllocation=0`, `DOTNET_TieredPGO=0`).

| Who guesses | Ping | Before | After |
|---|---|---|---|
| Jinwoo | 0 ms | 105 KB a second | 0 |
| Jinwoo | 80 ms | 167 KB | 0 |
| Kite | 140 ms | 222 KB | 0 |
| Braum, a wall as often as he can | 80 ms | 177 KB | 8.5 KB, only while a wall stands |

It is more than one tick 30 times a second, because every snapshot makes the client guess the last ones again: 73 ticks a second at 80 ms, about 2.3 KB each.

The server plays the same rules. A tick of a whole match with bots makes 2.1 KB instead of 4.3, and takes as long as before (32 µs, both on one machine in turns).
What is left there are lanes, camps, shots and deaths.

**Reading snapshots (T-151)** made another 146 KB a second in the same fight, and makes nothing any more. A client writes over the snapshots that have left `ClientState.Recent`
and that no later one builds on (`SnapshotPool`). So whoever keeps one longer than a frame takes a `Copy()`. Not a byte on the wire has changed. `SnapshotGarbageTests` looks
after both. What still makes something new are messages about events, a few dozen bytes each, and the packets with orders.

`QuietGuessTests` fails when one lambda, list or array comes back. `ReusedTickTests` compares everything a tick says with one that is made anew each time.

## What is not proven

- **Bots are not people.** They never misjudge, never panic and do not learn to use a foe's lag. How it feels at 80 ms only people can say.
- **Only one against one.** Not 3v3, no minions or camps.
- **Only these switches.** Somebody who tries for weeks may find another one. `PingTests` and the long run watch the known ones.
- **A pretend line.** Real ones have rushes of delay and loss that ours only copies roughly, and on ours no packet ever overtakes another.
- **That gliding up to 1.3 m looks better than a hop.** We counted the hops, nobody has seen the glide.

The measuring program is not in the game. It is kept on the branch `claude/run-T-077-1`, commit `d546f233`, folder `Tools/PingProbe`. The traces of T-084
come from the same program with a few more switches, on `claude/run-T-084-lab-1`.
