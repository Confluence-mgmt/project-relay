# Every ability against every ability

Michael's idea (`docs/VISION.md`, point 3): play how every ability meets every other one, so that we know where it breaks, where it
feels janky, and what the animation has to do. This page is written by `relay-tools matrix` between the two marks. The rest is by hand.

## What it found, and what became of it

The first run was with relay-1.9. T-065 changed the rules (rulings R69 to R73), and the tables below are from the rules with Kite in them (T-064).

| # | Before | Now |
|---|---|---|
| 1 | Phantom Step pushed whoever stood in its way up to 2.25 m, and came only half as far | It goes through and comes its 4.5 m. If someone stands at its end, it lands on its own line right past him or right in front of him, whichever is nearer, and he stays where he is. Only when that line has no free place, in a crowd, is he pushed a little |
| 2 | Dragon Kick's slide pushed up to 1 m | It stops at the body |
| 3 | Shoulder hit on the tick of the press | 3 ticks of windup. From the end of its reach it can now be blocked by looking, up close it stays a guess |
| 4 | Its stun put Braum 1 tick ahead up close and 9 at the end of the dash | Always 9, and a Sweep always lands |
| 5 | A perfect block held Braum for up to 29 ticks more | He is free on the next tick, exactly as Jinwoo is after his |
| 6 | A press in the last 4 ticks of a stun was lost | It comes out on the tick after the stun |
| 7 | Hundred Fists can be punished even when all of it hits: Jinwoo is 8 ticks behind, Sweep takes 6 | The same. A question of balance, not a flag |
| 8 | Only Braum's basic, the cross and the dragon could be blocked by looking | The same, and Shoulder from afar |
| 9 | Hundred Fists wins almost every exchange in which both stand still | The same, by 48 to 295 against Braum. He has to walk out or stop it |
| 10 | The engine is clean: no blow from the dead, nobody stuck, the seat never decides | The same |

79 flagged pairs became 15, all accepted: single ticks where two edges meet, and three that follow from the spec. **The table also found two mistakes in the first version of the fix:**
whoever dashed through a charging Braum was stunned in the middle of him and then thrown out, and whether a slide stopped at a charging Braum
depended on the seat. So a charge now catches a dash: he stops at the shoulder.

## With armor and magic resist (T-110)

Everything hurts a fifth to a third less, and nothing new happens. What counts as "one tick decides" went down with it, from 100 damage to 74, the smallest basic between the three
at level 1, so this page is as strict as before. Two rows are new for that reason alone: a bash of Braum's that misses a dash on one tick. A fist against Braum's basic is even now (74 each), and Hundred
Fists wins 213 against him instead of 295. All of it is level 1 against level 1, with the last button too.

## Kite joins

She brought 87 new pairs and 29 new flags: 21 arrows of a dead Kite and 8 single ticks at an edge. All accepted, none of them is jank. The tables showed
one thing that was, and no flag had asked for it: **no fist and no shield bash ever reached someone who just walks away.** T-082 changed that, see the next part.
One more thing was seen: up close nobody can block an arrow by looking (last press on 7), from 7 m everyone can (14). That is its flight, and stays: it pays to keep away from the archer's feet, or right on them.

## Vex joins (T-137)

He brought 105 new pairs and no broken flag. Ten new verdicts: nine single ticks where someone walks or dashes past an edge, and one that is new, **Vex walks out of Braum's bash** from the very end of its reach. Accepted: see there.
Lunge and Afterimage do nothing by themselves, so before the press the one has a mark on the foe and the other a leap up to him (`Press.Prepare`).

- **Lunge takes 8 ticks from every distance.** Nobody can block it by looking, as little as Shoulder up close. But the diamond on him says for four seconds that it may come, and a dash away in time gets out of it.
- **Afterimage no guard stops**, because it strikes the ground. It takes 17 ticks, and 7 of walking are enough to leave it: so it hits whoever is held, busy or not looking.

## A fist reaches who walks away

A blow landed up to 0.25 m past its reach. Jinwoo stands 6 ticks for his, Braum 9, and in that time the other one walks 1.2 to 1.8 m. So in ten seconds of chasing Kite, Braum landed nothing.

| Game | What happens when the target walks out of range during the windup |
|---|---|
| League | It lands. The windup only stops when the target gets [too far away](https://wiki.leagueoflegends.com/en-us/Basic_attack), is out of sight or dead, or the attacker does something else. The wiki gives no number, and we found none from Riot. Reach is counted [from edge to edge](https://wiki.leagueoflegends.com/en-us/Attack_range), 125 to 325 for melee |
| Dota | It lands. A melee blow misses only when the target is [more than 350 units past the reach](https://liquipedia.net/dota2/Attack_Range), and most melee heroes reach 150: so more than twice the reach again |
| Relay before | 0.25 m past a reach of 2.0 or 2.2 m, an eighth of it |
| Relay with T-082 | 2.0 m past it for a hero's blow on a hero, and he stands still. 7 of 100 blows landed from beyond 3 m, a third of Braum's on Kite |
| **Relay now (T-090)** | **He steps after him during the windup, and it lands up to 0.35 m past the reach** (`StepAfter`, `HeroReleaseGraceMm`) |

**The step.** Only a hero with a blow, only after a hero, and only while that one is out of reach. He walks at his own speed, so a slow or a root counts. Nobody asked for this walk, so it has limits:

- Stop, Hold and any other order end the blow and the step together, on the tick they arrive.
- It never pushes another hero: he stops before he would touch one. Minions give way to him as on any walk.
- At a wall it slides along as far as that brings him nearer, and never goes around it, away from the target.
- It never carries him into the reach of a hostile gate or core. If he already stands in it, he steps as usual.
- Out of sight he goes on to where the target was last seen. So brush gives the same result as open ground.

**Why 0.35 m.** It covers only what the step cannot: the victim's first step comes a tick earlier, and he may be a little faster. The most is 333 mm, a Jinwoo who walks away from a Braum. A dash gets away, and so does a run with a speed bonus from the end of the reach.
A new hero for whom it is too little shows up as `WalksOutOfIt`.

| Blow | Past its reach | Why |
|---|---|---|
| Hero on hero | 0.35 m and the step | Above. Melee only: an arrow follows its target anyway |
| Hero on minion | 0.25 m, as before | Minions stand and fight, or walk towards you. Nobody has complained, and last hits stay exactly as they were measured |
| Hero on camp | 0.25 m, as before | A beast walks to you, not away, until it goes home, and then it should get away. T-068 kept it |
| Hero on gate or core | does not matter | Neither of the two moves |
| Minion on anyone | 0.25 m, as before | You should be able to walk away from minions. Lanes stay as they are |
| Gates, cores, camps on anyone | no such number | Shots follow. A beast's slam looks at its own circle |

**What the animation has to show.** In 80,000 team fights without walls no blow landed from beyond 2.55 m, middle to middle:

| Blow | Half of them up to | 90 of 100 | 99 of 100 | The most |
|---|---:|---:|---:|---:|
| Jinwoo on Kite | 1.98 m | 2.12 m | 2.27 m | 2.35 m |
| Braum on Kite | 2.22 m | 2.35 m | 2.50 m | 2.55 m |
| Jinwoo on the others | 1.7 m | 1.97 m | 2.1 m | 2.35 m |
| Braum on the others | 1.6 to 1.75 m | 2.15 m | 2.34 m | 2.55 m |

So a lunge of 2 m is the normal one, and one of 2.5 m covers everything. Clips for 3 and 4 m are not needed for basics. The feet have to walk under the blow: up to 1.1 m for Jinwoo and 1.5 m for Braum. The victim sees himself further away, because
his own hero is drawn ahead: with about 130 ms of delay in 1.5 of 100 blows beyond 3 m, and in 0.4 beyond 3.5 m.

### What it does to the balance

The bots of T-062 on open ground, sides swapped, wins in 100. Duels: 3,000 for each pair, give or take 2. Three against three: 40,000 fights of random teams of these three heroes; the number is how
often a team wins, averaged over everyone who plays that hero.

| Past the reach | Jinwoo beats Kite | Braum beats Kite | Jinwoo beats Braum | 3v3: Jinwoo | 3v3: Braum | 3v3: Kite |
|---|---:|---:|---:|---:|---:|---:|
| 0.25 m (before) | 38 | 1 | 57 | 42 | 43 | **65** |
| 0.75 m | 59 | 6 | 57 | 43 | 45 | **62** |
| 1.0 m | 69 | 10 | 57 | 44 | 46 | 60 |
| 1.5 m | 84 | 22 | 57 | 45 | 48 | 57 |
| 2.0 m (T-082) | 84 | 27 | 57 | 45 | 49 | 56 |
| **the step and 0.35 m (now)** | **85** | **34** | **57** | **45** | **48** | **57** |

**A block of 2.5 s and a kick of 0.4 s (T-092).** The same bots, taught to hold the block, to walk around one and to wait. They measure a little apart from the table above, so the first row is the old Jinwoo again.

| Jinwoo | beats the old Jinwoo | beats Braum | beats Kite | 3v3: Jinwoo | 3v3: Braum | 3v3: Kite |
|---|---:|---:|---:|---:|---:|---:|
| Before: 6 ticks of guard, dragon on 27 | 50 | 54 | 81 | 46 | 48 | 57 |
| Only the block | 56 | 55 | 82 | 50 | 47 | 54 |
| Only the kick, 2.5 m wide | 71 | 78 | 96 | 52 | 46 | 52 |
| Both, 2.5 m wide | 77 | 78 | 97 | 56 | 45 | 49 |
| **Both, 2.0 m wide (now)** | **77** | **78** | **97** | **56** | **45** | **50** |
| Both, 2.0 m, 250 damage | - | - | - | 55 | 45 | 50 |

Nobody is above 60 in teams, at ranks 1, 3 and 6 and for weak, middle and strong bots (at most 57). **Alone he now beats Kite nearly always**, and that is the kick, not the block. The next price would be its damage.
The width hardly matters to bots, because they aim well. It gives a person one or two ticks more to step aside.

The rest of this part was measured with the 2.0 m. At rank 3 it is the same within 2, only Jinwoo beats Kite 87 instead of 84. **In teams it brings the three closer together.** Kite was too strong before, and nobody is above 60 now. Two Jinwoos and a Braum
against two Kites and a Braum win 41, before 12. A team with two Kites still wins 62: that is her number to watch.

**Alone against Jinwoo, Kite now loses 84 of 100.** No small number changes that without breaking something else (3,000 duels, 20,000 team fights each):

| With 2.0 m, and also | Jinwoo beats Kite | Jinwoo beats Braum | 3v3: Jinwoo / Braum / Kite |
|---|---:|---:|---:|
| Kite 1,080 HP instead of 980 | 77 | 57 | 43 / 48 / 59 |
| Vault 4.5 m instead of 3.8 | 81 | 57 | 45 / 48 / 57 |
| Vault back after 8 s instead of 10 | 83 | 57 | 45 / 48 / 57 |
| Kite walks 5.6 m a second instead of 5.4 | 81 | 57 | 45 / 48 / 57 |
| Jinwoo's fist 90 instead of 100 | 81 | 39 | 43 / 49 / 57 |
| Jinwoo 1,100 HP instead of 1,200 | 68 | 33 | 40 / 51 / 59 |

**What the step costs.** Braum misses Kite with 14 of 100 blows instead of 3, dashes included, Jinwoo with 10 instead of 3. In the reviewer's trial, where a step pushed whoever stood in the way, it was 6 and 7: the difference is mostly someone standing in between.
Around a corner of the real map 97 of 100 of Braum's blows still land, before all of them, and blows with a wall between the two are down by a third (1,283 to 877 of 9,764), through at most 0.85 m of it instead of 1.5.

So no number of a hero was changed. Should the duel matter, 100 more HP for Kite is the smallest counterweight, and brings her to the edge in teams. The bots only fight on open ground: no wall, no minions, no gate to run to.
### Why Braum loses to Kite

Measured before T-082, and the reason for it. "Nothing" is 0.25 m.

600 bot duels for each number, on open ground, rank 1, three levels of skill, give or take 2. The bots are those of T-062, with the rules of today.

| Changed | Braum beats Kite | Braum beats Jinwoo | Jinwoo beats Kite |
|---|---:|---:|---:|
| nothing | 1 | 44 | 40 |
| Kite without Vault and as slow as Braum | 1 | | |
| Braum 12% faster | 1 | 42 | |
| Kite reaches 5 m instead of 7 | 3 | | |
| Kite stands 9 ticks for an arrow instead of 6 | 15 | | |
| Braum stands 6 ticks for a bash instead of 9 | 7 | 60 | |
| **a blow lands up to 1.0 m past its reach** | **11** | **44** | **69** |
| the same with 1.5 m | 23 | 44 | 83 |
| 1.0 m, and Braum stands 6 ticks | 32 | 61 | 69 |
| 1.0 m, and Shoulder back after 8 s instead of 12 | 17 | 52 | 69 |

So it is neither her speed nor her Vault nor her reach. He gets to her and then cannot hit her: his bash takes 9 ticks on the spot, and she walks 1.8 m meanwhile. What is
left are Shoulder and Sweep, 255 damage every 12 seconds, and she needs 15 seconds for him.

T-082 took 2.0 m instead of the 1.0 m proposed here: with 1.0 m Jinwoo and Braum still hit nobody who starts at the end of their reach. A faster bash for Braum helps more against her and makes him too
strong against Jinwoo.

## How to use it

| Command (`dotnet run -c Release --project Tools/Relay.Tools -- ...`) | What it does |
|---|---|
| `matrix` | Plays everything and writes the tables below. Fails when a flag has no verdict, or a verdict has no flag any more |
| `matrix check` | Plays everything too, and fails when a pair is not as in `Tools/Relay.Tools/Matrix/known.txt`, when a flag has no verdict or a verdict no flag, or when someone has typed a number into the tables. The tests do the same on every check |
| `matrix accept` | The change was wanted: stores the new fingerprints and writes the tables |
| `matrix rehearse` | Plays three real and three made up heroes, and says what six cost in verdicts and seconds. Writes nothing |
| `matrix show "jinwoo E x braum W" 1000 0` | One meeting, tick by tick: distance in millimetres, and how many ticks later the second one presses |

A new hero or tree joins with one line at the end of `Roster.cs`. Nothing else knows any hero: distances, offsets and buttons follow from his numbers. `matrix` then prints each new cause in one
line, and the tables below begin with what is new about him.

**What is played.** Every pair of buttons, at every single tick between "the second is just done when the first presses" and the other way round.
At each of these: both stand at every distance that matters to one of them (touching, in reach of both basics, the end of each reach). Near and at the end of
the reach also: placed at 37 degrees, each one aiming beside on the very edge of every angle his button has
and one degree past it (45 degrees for shots and dashes), five ways of walking, both at 35% HP, both at 1 HP. All of it twice, with
the seats swapped. It is the real tick loop, and everything goes in as commands.

**Size.** Three heroes are 153 pairs and 392,000 short matches. Six are 561 pairs and 1.5 million: 30 to 45 seconds on GitHub's machine when nothing else runs there, 80 in the middle of all other tests.

**What it leaves out.** Walls, brush, other heroes, minions and camps. More than one button each, so no combos, no second charge, nothing kept in
the buffer behind another cast. Ranks and shields. Cooldowns after the meeting, and an open guard that takes nothing. Of the angles only straight, the two edges and
what walking brings. The network: `relay-tools duel` measures that. "Lands for sure" looks at time only, not at reach.

## Verdicts by cause

Six heroes give about 170 pairs with a flag. Nobody can judge those one by one, and nobody has to: almost every flag comes from one button, whoever stands on the other side. So a verdict is
given for a flag and its cause.

| Flag | Its cause |
|---|---|
| A shot of the dead, too little warning, a stun that leads nowhere, a shove, a basic that is walked out of | The button that did it |
| A block that costs more | The guard |
| A stun or a slow that is not felt | The victim's button that holds him for so long. But a stun or slow under 0.4 s is to blame itself: any quick button hides most of it |
| Exactly one tick decides, one of them walks or aims beside, and the same meeting 50 mm nearer or further or with the cursor 2 degrees on gives another result | `edge`. For all pairs together, as long as one pair has at most 3 such ticks and no more than one whole button hangs on it. Beyond that, or when so little changes nothing, the pair is a case of its own |
| Exactly one tick decides, and both fall on it, or stun each other on it for the same time and with less than 100 damage between them | `together`: the same tick, the same price for both. Fair. A trade that costs one of them more is the matter of that pair |
| A basic on someone who walks away that never even comes to a blow | The button with `never strikes` behind it, so that no verdict about a blow that lands too short speaks for it |
| Everything else | The two buttons together |

**A verdict goes only as far as it says.** "13 ticks after the death" was judged, 14 is open again and shows up alone with its pair. It may not say more than what happens either, or the next bad case would hide in it.
The old verdicts with a star did hide some: Rail was judged with "13 ticks" and flies up to 16 after her death, the dragon with "1 or 2" and flies up to 17. Both are the time of flight, and stay accepted.

**A dress rehearsal for six**, `matrix rehearse`: the three real heroes and three made up ones, one with a circle that strikes again and again around her, one with a blink, one with a long brace in place of a
heal. They give 171 pairs with a flag and **30 verdicts**, 12 of them single ticks where a hand's width changes nothing or a trade is not equal. `MatrixTests.Ready_for_six` plays it on every check: under 60 verdicts, and under 90 seconds on four cores. It counts the work and not the clock, because the other tests run at the same time.
To cost a third, it leaves out what the check plays anyway: the pairs of two real heroes, and the same meeting from the other seats in all but the first scene. That can only miss a `SeatDecides`, which no verdict may allow. So a real check for six costs about three times what the rehearsal says.

## What it cannot see yet

Braum's Rampart is in since T-086: a wall under the foe, between the two, behind him and with its end beside him, twice with a third person between them, and the flag `CaughtInAWall`. It found five mistakes on its
first runs, among them two people pushed into each other and one who stood still between two walls. It still plays one wall for each hero, on open ground: walls against map walls are the job of `RampartTests`. Sable is in since T-136: her areas lie at the foe and are over before a meeting ends, and her death takes them away (SPEC section 11). What the kit does not know, the matrix cannot play, and these parts need more than a line in `Roster.cs`:

| Part | What is missing | What would go unnoticed today |
|---|---|---|
| **Zones** | Since T-136 an area lies on the ground, stays when she walks away or is stunned, and goes when she dies. Still missing: a place to aim at that is not the foe | Two areas on one another. Standing inside for how long, and whether one can walk out: the flag for that only knows basics |
| **Blinks** | Played as a dash of one tick, so it already works where nothing is in the way. Missing: over a wall, onto a spot that is taken by a third one, out of sight | Whether an attack in its windup loses the target or follows it (a fist reaches 2.0 m past its reach, an arrow follows for up to 2 seconds). A blink to a place that nobody may stand on |
| **Heals** | There is none in the rules, and no event for one. "Who comes out ahead" counts damage only | A heal looks like doing nothing, and its pairs like lost ones. Missing are also: a heal on someone at full health, one on the same tick as the last blow (who wins?), and the friend: every meeting has two people, and a heal, a shield on others and Rampart are made for a third |

**Stuns on a single tick.** `OneTickDecides` counts damage, and of a stun only whether there is one. How long it holds is invisible at an edge: a stun of 90 ticks that grazes on one tick looks like one of 15, and its verdict says "100 damage".
Only where both stun each other on the same tick is the length compared.

## What we borrowed

- **Frame data and frame advantage** from fighting games: who can act first after a hit or a block, and by how much. Capcom teaches it that way, and a
  move that leaves you behind by at least the startup of the foe's fastest move [can be punished](https://game.capcom.com/cfn/sfv/column/131611?lang=en). Our rules
  `StunLeadsNowhere` and `BlockCostsMore` are that rule.
- **Design against the timing first, then animate to it**, from [frame data as a design table](https://www.gamedeveloper.com/design/theory-aiding-asymmetrical-balance-with-frame-data).
  It also warns that such numbers do not know reach or how hard something is to do. So we play the meetings and do not only compare numbers.
- **A test of every ability on every build**, from [Riot's build checks for League](https://www.riotgames.com/en/news/automated-testing-league-legends). They wait and allow a tolerance,
  because a live game is not exact. Our simulation is, so we compare every tick exactly. We found no public account of a full ability against ability table.
- **200 ms** as the time a person needs, from [measured simple reactions](https://www.blurbusters.com/human-reflex-part1-input-lag-and-the-limits-of-human-reaction-time). The best are at 150 ms, and
  [having to choose between two answers takes about half as long again](https://web.cs.wpi.edu/~claypool/papers/reaction-time/paper.pdf). With 80 ms of delay (SPEC section 21) that is 9 ticks, and for most people too few.

## Verdicts

A **bug** breaks a promise of the spec. A **change** works as written and feels wrong. Both need a ticket of their own, this one changes no rule. **Accepted** is fine
as it is, up to what stands in the third column. The first four columns are read by the command, so keep them as they are.

| Flag | Cause | Up to | Verdict | Why | What the animation has to show |
|---|---|---|---|---|---|
| OneTickDecides | edge | 357 damage | accepted | Someone circles, walks off or aims beside, and on one tick the end of a reach, of a guard, of a dash or of a cone just touches him or just does not. Two edges meet, nothing is wrong. Each of these was played again 50 mm and 2 degrees beside, and came out another way. | Reach, cone and guard are drawn at their true size and on exactly their ticks. See the next table. |
| OneTickDecides | together | 132 damage | accepted | Both fall, or both are stunned for the same time, on the very same tick. One tick apart the earlier one wins. A race, and fair to both. | Both fall on that tick, neither one first. No hit pause that would hide who was first. |
| OneTickDecides | jinwoo basic x jinwoo E | 80 damage | accepted | He dashes at the puncher and right through him. That brings him only 2.5 to 2.7 m behind, so only on the very tick of the punch does it get him out of it. Nobody aims for that: dashing away is the answer to a punch, and it has room. It costs one punch. | The puncher turns after him, and the fist lands where the ribbon ends. |
| OneTickDecides | jinwoo basic x kite E | 85 damage | accepted | The same with a vault that goes 45 degrees past him. | She lands on tick 7, and the fist meets her there. |
| OneTickDecides | jinwoo E x braum basic | 74 damage | accepted | The same dash past Braum: only on the very tick of the bash does it bring him out of its reach. It costs one bash. It was always so, but a bash of 92 counted as less than one punch until T-110. | The shield meets the air where he was. |
| OneTickDecides | braum basic x kite E | 78 damage | accepted | The same with her vault past Braum. | As with Jinwoo's dash. |
| OneTickDecides | jinwoo basic x braum R | 74 damage | accepted | He walks around the wall while Braum walks at him, and swings just as Braum gets out of his reach behind the end of the wall. That one punch misses. The next one is 30 ticks later. | The punch misses visibly. |
| OneTickDecides | kite Q x kite E away | 123 damage | accepted | She vaults out of Thread's end. The streak ends at 10 m and still touches her at 11 m from the bow. Pressed on tick 13 she is at 11.1 m when it ends, on 12 at 10.96 m, because she started nearer, and on 14 at 10.8 m, because she is still in the air. So there is one best tick, 14 cm wide, and she has to find it by herself. | The streak ends visibly at 10 m, with its full width of 1 m at the end. She is drawn in the air where she really is. |
| StunNotFelt | jinwoo R | 3 ticks lost | accepted | The dragon left on 12 and he stands in his own recovery until 23. A stun that late takes little from him. Stun him before 12 and you save yourself. | 12 is a visible turning point: before it he leaps, after it he is spent. The stun stars still show, or it looks like a bug. |
| OneTickDecides | jinwoo R x braum Q | 124 damage | accepted | Braum circles, and Jinwoo leaps past him at arm's length. Pressed on the one tick on which he passes, Sweep strikes where he was, and he lands behind it. A tick sooner or later it hits. That is the leap getting him out of a blow, as a dash does, and nobody can aim for it. | He passes at Braum's side in the air. The arc closes behind him. |
| BothLost | braum R x kite basic | 0 | accepted | A wall between the two is there for this. She stands still to shoot instead of walking into the wall, so it does not hurt her, and her arrow ends at it. Both see why nothing happened. | The arrow breaks on the stone, with a sound. |
| BothLost | braum R x kite Q | 0 | accepted | The same for Thread. Up to tick 7 the streak is through before the wall is up, and it hits. | The streak ends on the stone. |
| BothLost | braum R x kite R | 0 | accepted | The same for Rail, on 26 ticks: Braum's answer to the longest shot in the game. She sees the seam for 17 ticks and can hold the shot. | The bolt ends on the stone, and the seam shows from the first tick on. |
| OneTickDecides | jinwoo E x braum R | 131 damage | accepted | He dashes past Braum, and the wall goes to where he was when Braum pressed. On one tick that is where the dash ends, on the others it is before or behind him. The dash is over long before the wall is up, so he still has 10 ticks to step off the seam. | The seam lies where the wall will be, from the press on. |
| OneTickDecides | braum W x braum E | 76 damage | accepted | He walks backwards behind his shield until its last tick, and the charge can just catch up with him. Pressed on 48 it is blocked, on 49 the shield is down, on 50 he is too far away. | The shield goes down on tick 60, not before. |
| OneTickDecides | braum E x braum R | 76 damage | accepted | On tick 17 the wall rises and the charge strikes. Pressed one tick earlier the stun stops the wall, one later the wall stops the charge, and on the very same tick both happen. A race, and the wall's damage against the charge's and its stun. | Both on that tick: the wall is up, and he staggers next to it. |
| OneTickDecides | braum R x braum R | 129 damage | accepted | Both walk at each other and raise one each. The second one walks around the first wall, and whether he is within 1 m of the other's line when it rises hangs on the tick on which he turned. | The line hurts on both sides as wide as the dust flies, 1 m. |
| OneTickDecides | braum R x kite Q | 107 damage | accepted | The wall rises with its end beside her and moves her 0.24 m aside, just while Thread flies. One tick earlier or later the streak passes that end, on this one it touches it. | The end of the wall is where it is drawn. |
| OneTickDecides | braum R x kite E | 135 damage | accepted | She vaults over him while he raises it. Where she lands decides whether she is 1 m from the line. She sees the seam and may walk on. | The seam lies there while she is in the air. |
| OneTickDecides | braum R x kite E away | 135 damage | accepted | The same with the vault away: aimed at where she is on one tick of the vault, the wall comes up out of reach of where she lands. | As above. |
| OneTickDecides | braum R x kite R | 230 damage | accepted | As with Thread: on one tick the bolt touches the end of the wall that has just moved her aside. She can shoot past any other end. | As with Thread. |
| BothLost | braum E x sable R | 0 | accepted | Both walk at each other and press at 6.5 m. She stops to draw, so his charge ends just before her, and it carries him to the very edge of the circle, which lies where he was. A charge is a way out of an Eclipse, and she has paid for hers. | The circle lies still while he leaves it, and the charge ends short of her in plain sight. |
| BothLost | braum R x sable basic | 0 | accepted | A wall between the two is there for this, as with Kite's arrow. | The bolt breaks on the stone. |
| OneTickDecides | jinwoo Q x sable R | 114 damage | accepted | Eclipse strikes and stuns him between two of his fists. Which of them still lands hangs on the tick. A race, as with every stun into the Fists. | The ring closes to the middle on the tick it strikes, so he sees which fist is his last. |
| OneTickDecides | jinwoo E x sable Q | 127 damage | accepted | He dashes across the strip, and it breaks under him on one tick of the way. | The front runs along the strip and is at its end when it breaks. |
| OneTickDecides | jinwoo R x sable R | 156 damage | accepted | The slide of the kick ends at the edge of the circle, where a few centimetres decide. | The edge of the circle is as sharp as what it does. |
| OneTickDecides | braum E x sable R | 197 damage | accepted | She walks around him, and the end of his charge lies at the edge of the circle on one tick. | As above. |
| OneTickDecides | braum E away x sable R | 197 damage | accepted | The same with the charge away from her: on one tick it just does not get him out. | As above. |
| OneTickDecides | braum R x sable Q | 125 damage | accepted | The wall that rises puts him or her aside, and on one tick that is off the strip or into it. | He is seen to move, and the strip does not. |
| OneTickDecides | braum R x sable R | 133 damage | accepted | The same with the wall and the edge of the circle. | As above. |
| OneTickDecides | kite Q x sable R | 123 damage | accepted | She walks after him, and he is at the end of Thread and at the edge of the circle on the same ticks. | Both edges are drawn where they are. |
| SlowNotFelt | sable E | 0 ticks slowed | accepted | A field on the ground slows whoever is in it, for as long as he is in it. Who dashes out, holds a shield up, stands still for a cast or is about to die loses nothing. That is the answer to a Glyph. | The spokes turn as long as it slows, and nobody outside its edge is slow. |
| SlowNotFelt | jinwoo R | 0 ticks slowed | accepted | The same: his slide carries him through. | As above. |
| SlowNotFelt | braum E away | 0 ticks slowed | accepted | The same with his charge out of it. | As above. |
| SlowNotFelt | braum R | 0 ticks slowed | accepted | The same: he stands to raise the wall. | As above. |
| SlowNotFelt | kite Q | 1 ticks slowed | accepted | The same: she stands to shoot. | As above. |
| SlowNotFelt | kite E away | 4 ticks slowed | accepted | The same with her vault out of it. | As above. |
| SlowNotFelt | kite R | 1 ticks slowed | accepted | The same: she stands to aim. | As above. |
| SlowNotFelt | sable Q | 5 ticks slowed | accepted | The same: she stands to draw. | As above. |
| SlowNotFelt | mira Q | 4 ticks slowed | accepted | The same: she stands to throw. | As above. |
| OneTickDecides | sable Q x vex E | 127 damage | accepted | He leaps at her while the strip breaks, and on one tick his way is just in it or just out of it. | The strip is as wide as what it does, and he is seen on his way. |
| OneTickDecides | sable R x vex E | 200 damage | accepted | The same with the edge of the circle: he follows her out of it, and the tick decides whether he was fast enough. | The ring closes on the tick it strikes. |
| ShotFromTheGrave | sable basic | 9 ticks after the death | accepted | As Kite's arrow: a bolt that has left finds its target. | The bolt leaves the prism on 7, before she falls. What she drew on the ground goes with her (SPEC section 11). |
| ShotFromTheGrave | mira basic | 7 ticks after the death | accepted | As with Kite's arrow: the orb that has left her staff finds its target. | The orb leaves the ring of the staff on 6, before she falls. |
| ShotFromTheGrave | mira Q | 10 ticks after the death | accepted | The same for Pulse, and it also heals the friend it meets. Her beacon and her field are gone when she dies (SPEC section 11). | The bolt has left on 6. Beacon and field go out on the very tick of her death. |
| BothLost | braum R x mira basic | 0 | accepted | As with Kite: a wall between the two is there for this. | The orb breaks on the stone, with a sound. |
| BothLost | braum R x mira Q | 0 | accepted | The same for Pulse. Up to tick 7 it is through before the wall is up. | The bolt ends on the stone. |
| OneTickDecides | braum R x mira Q | 106 damage | accepted | As with Thread: on one tick the bolt touches the end of the wall that has just moved her aside. | The end of the wall is where it is drawn. |
| WalksOutOfIt | braum basic | 433 mm too far | accepted | Vex is the fastest hero and Braum the slowest. Whoever turns to run at the very end of Braum's reach gets out of that one bash, and only Vex. A little nearer it lands, and after Sweep or Shoulder too. That is what being fast is for. | The bash sweeps the air behind him. |
| OneTickDecides | jinwoo basic x vex R | 119 damage | accepted | One circles the other. The afterimage strikes the ground, and on one tick he is just walking off it, and the punch comes or does not. | The strip lies there from the press, exactly as wide as what is hit. |
| OneTickDecides | jinwoo Q x vex basic | 90 damage | accepted | Jinwoo walks away while he hits, and Vex after him. On one tick a jab just does not reach any more. | A jab ends where it reaches. |
| OneTickDecides | jinwoo E x vex E | 80 damage | accepted | Phantom Step out of a Lunge: he sees it, dashes, and is gone. On one tick he is still near enough at the end. A dash at the right moment is meant to beat it. | Vex lands with the blades out, and they close on air or on him. |
| OneTickDecides | braum E x vex E | 77 damage | accepted | Charge and leap cross. Whether Braum still catches him in the air depends on where both are on that tick. | The shield meets him in the air, and there he stops. |
| OneTickDecides | braum E away x vex E | 74 damage | accepted | As with Phantom Step, only slower: the charge away gets him out on one tick and not on the next. | As above. |
| OneTickDecides | braum R x vex E | 74 damage | accepted | The wall comes up between the two while he leaps. On one tick it stops him, on the next he is through. | The seam says where it comes. |
| OneTickDecides | kite E x vex Q | 76 damage | accepted | She vaults past him while he cuts, and one of the two cuts meets her or does not. | Two cuts with a beat between them: 5 and 14. |
| OneTickDecides | kite E away x vex E | 85 damage | accepted | As with Phantom Step. | As above. |
| OneTickDecides | vex basic x vex R | 200 damage | accepted | As with Jinwoo's punch: one walks around the other and off the strip. | As above. |
| ShotFromTheGrave | jinwoo R | 17 ticks after the death | accepted | SPEC section 38: what is released stays. League and Dota do the same with what is in the air. | The dragon stays whole and bright after its master falls. It has left the body visibly on 12. |
| ShotFromTheGrave | kite basic | 8 ticks after the death | accepted | The same: an arrow that has left the bow finds its target. | The arrow leaves the string on 6, before she falls. Her own body lets go of the bow at once. |
| ShotFromTheGrave | kite Q | 13 ticks after the death | accepted | The same for Thread. | The streak starts at the bow on 6 and shows its whole length, so everyone sees that it is already on its way. |
| ShotFromTheGrave | kite R | 17 ticks after the death | accepted | The same for Rail. Whoever kills her before tick 24 stops it, after that he has to step aside. | The aiming line goes out at once when she dies before 24. When it stays, the shot is out. |

### What the single ticks ask of the animation

By hand, and not read by the command.

| Button | What has to be seen |
|---|---|
| jinwoo Q | The fists' cone has a hard edge where it ends. The cross lands on 48 |
| jinwoo W | Both arms go up on the press, and the arc of 60 degrees to either side stands in front of him from tick 0 to 74, turned to where he pressed, whichever way he steps. It is gone on the very tick on which he does something else |
| jinwoo E | The ribbon ends where he really is on each of the ticks 0 to 6 |
| jinwoo R | The dragon leaves the heel on 12 and is as wide as what hurts, 2.0 m. Who dies before that breaks off with no trace of a dragon |
| braum Q | The arc is drawn at its full 3.2 m on tick 6 with its true ends, so that a near miss looks like one |
| braum W | The shield is up from tick 0 to 59 and stands where the cursor was at the press, whichever way he steps. The first hit rings on it and pushes nothing. After that it hangs a little lower, and the next ones shake him: half of each goes through |
| braum R | The seam lies on the ground from the press on, exactly where the wall will be. The stone stands on tick 17, 5 m by 0.5 m, and is gone 75 ticks later at once |
| braum E | The impact is where the two bodies meet, in the run and not at the end. Two charges share one impact and stagger the same way back. A charge that misses stops visibly on 11 |
| kite Q | The streak is 1 m wide, as wide as what hurts, and ends visibly at 10 m |
| kite W | The arc is there on 0 to 5 only |
| kite E | She lands on tick 7 |
| kite R | A clear snap of the string on 24. A stun before it tears the line |

## Played

<!-- played: do not edit, relay-tools matrix writes this -->

561 pairs, 2,035,381 matches.

### New: mira

155 pairs, 45 of them with a flag. 6 causes that were not there without this hero:

| Flag | Cause | Pairs | Times | The worst | Simplest scene | Verdict |
|---|---|---:|---:|---|---|---|
| BothLost | braum R x mira basic | 1 | 19 | 0 | braum R x mira basic, 7.0 m, walking stands / closer, the wall between, both press on tick 0, seen on tick 0 | accepted |
| BothLost | braum R x mira Q | 1 | 7 | 0 | braum R x mira Q, 7.0 m, walking stands / closer, the wall between, the second presses 8 later, seen on tick 8 | accepted |
| OneTickDecides | braum R x mira Q | 1 | 1 | 106 damage | braum R x mira Q, 7.0 m, the wall beside, the second presses 10 later, seen on tick 10: 106 damage | accepted |
| ShotFromTheGrave | mira basic | 18 | 180 | 7 ticks after the death | jinwoo basic x mira basic, 1.8 m, both at 1 HP, both press on tick 0, seen on tick 8: 2 ticks after the death | accepted |
| ShotFromTheGrave | mira Q | 18 | 147 | 10 ticks after the death | jinwoo basic x mira Q, 1.8 m, both at 1 HP, both press on tick 0, seen on tick 7: 1 ticks after the death | accepted |
| SlowNotFelt | mira Q | 1 | 1 | 4 ticks slowed | sable E x mira Q, 8.0 m, walking closer / away, the second presses 6 later, seen on tick 6: 4 ticks slowed | accepted |

Best meetings: sable E x mira R (+114), jinwoo W x mira R (+107), kite E x mira Q (+104). Worst: jinwoo Q x mira W (-263), kite R x mira E (-258), kite R x mira W (-229). The number is the average damage lead.

### Everything flagged, by cause

181 pairs with a flag, 62 causes. A cause is judged once, and only as far as the verdict says.

| Flag | Cause | Pairs | Times | The worst | Simplest scene | Verdict |
|---|---|---:|---:|---|---|---|
| BothLost | braum R x kite basic | 1 | 9 | 0 | braum R x kite basic, 7.0 m, walking stands / closer, the wall between, the second presses 5 later, seen on tick 5 | accepted |
| BothLost | braum R x kite Q | 1 | 6 | 0 | braum R x kite Q, 7.0 m, walking stands / closer, the wall between, the second presses 8 later, seen on tick 8 | accepted |
| BothLost | braum R x kite R | 1 | 26 | 0 | braum R x kite R, 7.0 m, walking stands / closer, the wall between, both press on tick 0, seen on tick 0 | accepted |
| BothLost | braum E x sable R | 1 | 8 | 0 | braum E x sable R, 6.5 m, walking closer / closer, both press on tick 0, seen on tick 0 | accepted |
| BothLost | braum R x sable basic | 1 | 19 | 0 | braum R x sable basic, 7.0 m, walking stands / closer, the wall between, both press on tick 0, seen on tick 0 | accepted |
| BothLost | braum R x mira basic | 1 | 19 | 0 | braum R x mira basic, 7.0 m, walking stands / closer, the wall between, both press on tick 0, seen on tick 0 | accepted |
| BothLost | braum R x mira Q | 1 | 7 | 0 | braum R x mira Q, 7.0 m, walking stands / closer, the wall between, the second presses 8 later, seen on tick 8 | accepted |
| OneTickDecides | jinwoo basic x jinwoo E | 1 | 11 | 80 damage | jinwoo basic x jinwoo E, 1.8 m, both press on tick 0, seen on tick 0: 80 damage | accepted |
| OneTickDecides | together | 2 | 2 | 132 damage | braum E x braum E, 1.0 m, both press on tick 0, seen on tick 0: 76 damage | accepted |
| OneTickDecides | jinwoo basic x braum R | 1 | 1 | 74 damage | jinwoo basic x braum R, 7.0 m, walking closer / closer, the first presses 40 later, seen on tick 40: 74 damage | accepted |
| OneTickDecides | jinwoo E x braum basic | 1 | 7 | 74 damage | jinwoo E x braum basic, 1.8 m, the first presses 3 later, seen on tick 3: 74 damage | accepted |
| OneTickDecides | edge | 34 | 41 | 357 damage | jinwoo E x braum Q, 4.5 m, walking closer / away, both press on tick 0, seen on tick 0: 124 damage | accepted |
| OneTickDecides | jinwoo E x braum R | 1 | 2 | 131 damage | jinwoo E x braum R, 1.8 m, the first aims 45 degrees beside, the second presses 2 later, seen on tick 2: 131 damage | accepted |
| OneTickDecides | jinwoo R x braum Q | 1 | 1 | 124 damage | jinwoo R x braum Q, 1.8 m, walking stands / around, the second presses 6 later, seen on tick 6: 124 damage | accepted |
| OneTickDecides | jinwoo basic x kite E | 1 | 1 | 85 damage | jinwoo basic x kite E, 1.8 m, the second aims 45 degrees beside, the first presses 1 later, seen on tick 1: 85 damage | accepted |
| OneTickDecides | jinwoo Q x sable R | 1 | 1 | 114 damage | jinwoo Q x sable R, 1.8 m, both at 35% HP, the second presses 21 later, seen on tick 21: 114 damage | accepted |
| OneTickDecides | jinwoo E x sable Q | 1 | 3 | 127 damage | jinwoo E x sable Q, 4.5 m, the second aims 45 degrees beside, the first presses 12 later, seen on tick 12: 127 damage | accepted |
| OneTickDecides | jinwoo R x sable R | 1 | 1 | 156 damage | jinwoo R x sable R, 15.0 m, the first presses 16 later, seen on tick 16: 156 damage | accepted |
| OneTickDecides | jinwoo basic x vex R | 1 | 2 | 119 damage | jinwoo basic x vex R, 1.7 m, walking stands / around, the first presses 7 later, seen on tick 7: 81 damage | accepted |
| OneTickDecides | jinwoo Q x vex basic | 1 | 1 | 90 damage | jinwoo Q x vex basic, 1.7 m, walking away / closer, the second presses 11 later, seen on tick 11: 90 damage | accepted |
| OneTickDecides | jinwoo E x vex E | 1 | 1 | 80 damage | jinwoo E x vex E, 1.0 m, the first presses 1 later, seen on tick 1: 80 damage | accepted |
| OneTickDecides | braum W x braum E | 1 | 2 | 76 damage | braum W x braum E, 2.0 m, walking away / closer, the second presses 49 later, seen on tick 49: 76 damage | accepted |
| OneTickDecides | braum E x braum R | 1 | 9 | 76 damage | braum E x braum R, 2.0 m, the first presses 12 later, seen on tick 12: 76 damage | accepted |
| OneTickDecides | braum R x braum R | 1 | 4 | 129 damage | braum R x braum R, 7.0 m, walking closer / closer, the first presses 12 later, seen on tick 12: 129 damage | accepted |
| OneTickDecides | braum basic x kite E | 1 | 1 | 78 damage | braum basic x kite E, 1.0 m, the second presses 2 later, seen on tick 2: 78 damage | accepted |
| OneTickDecides | braum R x kite Q | 1 | 1 | 107 damage | braum R x kite Q, 7.0 m, the wall beside, the second presses 10 later, seen on tick 10: 107 damage | accepted |
| OneTickDecides | braum R x kite E | 1 | 2 | 135 damage | braum R x kite E, 2.0 m, walking stands / away, the wall behind, the first presses 5 later, seen on tick 5: 135 damage | accepted |
| OneTickDecides | braum R x kite E away | 1 | 1 | 135 damage | braum R x kite E away, 2.0 m, the wall beside, the first presses 7 later, seen on tick 7: 135 damage | accepted |
| OneTickDecides | braum R x kite R | 1 | 1 | 230 damage | braum R x kite R, 7.0 m, the wall beside, the first presses 8 later, seen on tick 8: 230 damage | accepted |
| OneTickDecides | braum E x sable R | 1 | 3 | 197 damage | braum E x sable R, 2.0 m, walking stands / around, the first presses 12 later, seen on tick 12: 78 damage | accepted |
| OneTickDecides | braum E away x sable R | 1 | 1 | 197 damage | braum E away x sable R, 2.0 m, walking stands / around, the first presses 16 later, seen on tick 16: 197 damage | accepted |
| OneTickDecides | braum R x sable Q | 1 | 1 | 125 damage | braum R x sable Q, 2.0 m, walking closer / closer, the second presses 31 later, seen on tick 31: 125 damage | accepted |
| OneTickDecides | braum R x sable R | 1 | 1 | 133 damage | braum R x sable R, 7.0 m, walking stands / closer, the wall between, the first presses 10 later, seen on tick 10: 133 damage | accepted |
| OneTickDecides | braum E x vex E | 1 | 1 | 77 damage | braum E x vex E, 6.0 m, walking closer / away, the second presses 6 later, seen on tick 6: 77 damage | accepted |
| OneTickDecides | braum E away x vex E | 1 | 6 | 74 damage | braum E away x vex E, 1.7 m, the second presses 4 later, seen on tick 4: 74 damage | accepted |
| OneTickDecides | braum R x vex E | 1 | 2 | 74 damage | braum R x vex E, 7.0 m, walking stands / closer, the wall between, the second presses 13 later, seen on tick 13: 74 damage | accepted |
| OneTickDecides | braum R x mira Q | 1 | 1 | 106 damage | braum R x mira Q, 7.0 m, the wall beside, the second presses 10 later, seen on tick 10: 106 damage | accepted |
| OneTickDecides | kite Q x kite E away | 1 | 1 | 123 damage | kite Q x kite E away, 5.0 m, walking closer / away, the second presses 13 later, seen on tick 13: 123 damage | accepted |
| OneTickDecides | kite Q x sable R | 1 | 3 | 123 damage | kite Q x sable R, 5.0 m, walking away / closer, the first presses 22 later, seen on tick 22: 123 damage | accepted |
| OneTickDecides | kite E x vex Q | 1 | 3 | 76 damage | kite E x vex Q, 3.8 m, walking closer / closer, the second presses 6 later, seen on tick 6: 76 damage | accepted |
| OneTickDecides | kite E away x vex E | 1 | 2 | 85 damage | kite E away x vex E, 1.7 m, walking closer / closer, both press on tick 0, seen on tick 0: 85 damage | accepted |
| OneTickDecides | sable Q x vex E | 1 | 1 | 127 damage | sable Q x vex E, 1.7 m, walking stands / around, the second presses 10 later, seen on tick 10: 127 damage | accepted |
| OneTickDecides | sable R x vex E | 1 | 1 | 200 damage | sable R x vex E, 1.7 m, walking away / closer, the second presses 20 later, seen on tick 20: 200 damage | accepted |
| OneTickDecides | vex basic x vex R | 1 | 1 | 200 damage | vex basic x vex R, 1.7 m, walking around / stands, the first presses 5 later, seen on tick 5: 200 damage | accepted |
| ShotFromTheGrave | jinwoo R | 12 | 100 | 17 ticks after the death | jinwoo R x braum R, 7.5 m, both at 1 HP, both press on tick 0, seen on tick 18: 1 ticks after the death | accepted |
| ShotFromTheGrave | kite basic | 17 | 165 | 8 ticks after the death | jinwoo basic x kite basic, 1.8 m, both at 1 HP, both press on tick 0, seen on tick 7: 1 ticks after the death | accepted |
| ShotFromTheGrave | kite Q | 18 | 168 | 13 ticks after the death | jinwoo basic x kite Q, 1.8 m, both at 1 HP, both press on tick 0, seen on tick 7: 1 ticks after the death | accepted |
| ShotFromTheGrave | kite R | 18 | 200 | 17 ticks after the death | jinwoo R x kite R, 14.0 m, both at 1 HP, both press on tick 0, seen on tick 40: 11 ticks after the death | accepted |
| ShotFromTheGrave | sable basic | 18 | 207 | 9 ticks after the death | jinwoo R x sable basic, 7.5 m, both at 1 HP, both press on tick 0, seen on tick 19: 3 ticks after the death | accepted |
| ShotFromTheGrave | mira basic | 18 | 180 | 7 ticks after the death | jinwoo basic x mira basic, 1.8 m, both at 1 HP, both press on tick 0, seen on tick 8: 2 ticks after the death | accepted |
| ShotFromTheGrave | mira Q | 18 | 147 | 10 ticks after the death | jinwoo basic x mira Q, 1.8 m, both at 1 HP, both press on tick 0, seen on tick 7: 1 ticks after the death | accepted |
| StunNotFelt | jinwoo R | 1 | 37 | 3 ticks lost | jinwoo R x braum E, 5.0 m, the second presses 5 later, seen on tick 12: 3 ticks lost | accepted |
| SlowNotFelt | sable E | 27 | 1522 | 0 ticks slowed | braum E x sable E, 4.7 m, both press on tick 0, seen on tick 6: 0 ticks slowed | accepted |
| SlowNotFelt | jinwoo R | 1 | 27 | 0 ticks slowed | jinwoo R x sable E, 9.5 m, both at 1 HP, both press on tick 0, seen on tick 6: 0 ticks slowed | accepted |
| SlowNotFelt | braum E away | 1 | 9 | 0 ticks slowed | braum E away x sable E, 4.7 m, walking closer / closer, the first presses 75 later, seen on tick 78: 5 ticks slowed | accepted |
| SlowNotFelt | braum R | 1 | 14 | 0 ticks slowed | braum R x sable E, 2.0 m, both at 1 HP, both press on tick 0, seen on tick 6: 0 ticks slowed | accepted |
| SlowNotFelt | kite Q | 1 | 1 | 1 ticks slowed | kite Q x sable E, 4.7 m, both at 1 HP, the first presses 6 later, seen on tick 6: 1 ticks slowed | accepted |
| SlowNotFelt | kite E away | 1 | 4 | 4 ticks slowed | kite E away x sable E, 4.7 m, walking closer / closer, the first presses 79 later, seen on tick 83: 5 ticks slowed | accepted |
| SlowNotFelt | kite R | 1 | 36 | 1 ticks slowed | kite R x sable E, 4.7 m, both at 1 HP, both press on tick 0, seen on tick 6: 1 ticks slowed | accepted |
| SlowNotFelt | sable Q | 1 | 1 | 5 ticks slowed | sable Q x sable E, 8.0 m, walking away / closer, the first presses 6 later, seen on tick 6: 5 ticks slowed | accepted |
| SlowNotFelt | mira Q | 1 | 1 | 4 ticks slowed | sable E x mira Q, 8.0 m, walking closer / away, the second presses 6 later, seen on tick 6: 4 ticks slowed | accepted |
| WalksOutOfIt | braum basic | 2 | 2 | 433 mm too far | braum basic x vex basic, 2.2 m, walking closer / away, both press on tick 0, seen on tick 9: 433 mm too far | accepted |

### The rules for a flag

| Flag | What the player would say | |
|---|---|---|
| `HitFromTheDead` | A blow of someone who was already dead before this tick. | broken: may never happen |
| `HitOnTheDead` | Something still happens to someone who is dead. | broken: may never happen |
| `EffectWithoutCause` | I am hurt, stunned or stopped, or my own move is gone, and nothing on the screen explains it. Or one blow hits twice. | broken: may never happen |
| `StuckInEachOther` | We stand in each other and do not come apart. | broken: may never happen |
| `SeatDecides` | The same press at the same time has another result only because I sit in the other seat. | broken: may never happen |
| `DashThrowsHim` | His dash ends where I stand, and I am the one who is moved. | broken: may never happen |
| `ShovedWithoutAHit` | I stood still, no hit touched me, and his dash or slide moved me. What moves me after a hit is not counted. | broken: may never happen |
| `CaughtInAWall` | I stand in a wall, or I want to walk around it and stay where I am. | broken: may never happen |
| `OrderEaten` | I pressed at most 4 ticks too early, and the press is lost instead of kept. | broken: may never happen |
| `BothLost` | We both pressed, both would have worked alone, and together neither did anything. | janky: needs a verdict |
| `OneTickDecides` | Exactly one tick (33 ms) gives another result than the tick before and the tick after, and at least one basic of damage or a stun hangs on it. | janky: needs a verdict |
| `HitWithoutWarning` | I am hit less than 100 ms after the press, so there was nothing to see. | janky: needs a verdict |
| `ShotFromTheGrave` | The shot of a dead hero still hits me. | janky: needs a verdict |
| `StunNotFelt` | I stunned him, but he was busy anyway and lost less than 200 ms. | janky: needs a verdict |
| `SlowNotFelt` | I slowed him, but he could not have walked faster anyway and lost less than 200 ms. | janky: needs a verdict |
| `StunLeadsNowhere` | I stunned him, but before I am free and my fastest other hit lands, he can act again. | janky: needs a verdict |
| `BlockCostsMore` | I blocked, and while I am still held he hits me for more than I blocked. | janky: needs a verdict |
| `WalksOutOfIt` | I caught him in reach and attacked, and he got away only by walking on. For the basic: an aimed button may be walked out of, a target may not. | janky: needs a verdict |

### Who comes out ahead

Average damage lead of the row's hero over all offsets and distances, both standing and aiming well. `!` means: something is flagged.

| jinwoo \ jinwoo | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | 0 | -228 | +9 | +70 ! | +48 | -90 |
| **Q** | +228 | 0 ! | +123 | +98 | +99 | +31 |
| **W** | -9 | -123 | 0 | 0 | 0 | -53 |
| **E** | -70 ! | -98 | 0 | 0 | 0 | -134 |
| **E away** | -48 | -99 | 0 | 0 | 0 | -121 |
| **R** | +90 | -31 | +53 | +134 | +121 | 0 ! |

| jinwoo \ braum | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | 0 | -50 | +10 | -3 | +61 | -108 ! |
| **Q** | +213 | +133 | +163 | +33 | +83 | +31 |
| **W** | -10 | -20 | 0 | -22 | 0 | -131 |
| **E** | -68 ! | -62 ! | 0 | -72 | -9 ! | -104 ! |
| **E away** | -39 | -48 | 0 | -46 | 0 | -102 ! |
| **R** | +92 | +77 ! | +60 | +73 ! | +120 | -1 ! |

| jinwoo \ kite | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | +24 ! | -31 ! | +53 | +83 ! | +60 | -180 ! |
| **Q** | +159 ! | +60 ! | +267 | +134 ! | +99 | -71 ! |
| **W** | -12 | -28 | 0 | 0 | 0 | -96 |
| **E** | -61 | -105 | 0 | 0 | 0 | -186 |
| **E away** | -61 | -89 | 0 | 0 | 0 | -189 |
| **R** | +110 ! | +62 ! | +138 | +141 | +126 | -89 ! |

| jinwoo \ sable | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | +31 ! | -42 | +53 | +85 ! | -124 |
| **Q** | +166 ! | +49 | +267 | +176 ! | -104 ! |
| **W** | -11 | -127 | 0 | 0 ! | -200 |
| **E** | -54 | -61 ! | 0 | 0 ! | -135 |
| **E away** | -54 | -74 | 0 | 0 ! | -108 |
| **R** | +112 ! | +50 ! | +135 | +156 ! | -70 ! |

| jinwoo \ vex | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | +12 | -63 | +50 ! | +1 | -119 ! |
| **Q** | +246 ! | +190 | +257 | +198 | +12 |
| **W** | -8 | -33 | 0 | -10 | -200 |
| **E** | -59 | -60 | 0 | -78 ! | -119 |
| **E away** | -40 | -60 | 0 | -38 | -14 |
| **R** | +98 | +67 | +133 | +96 ! | -46 ! |

| jinwoo \ mira | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | +25 ! | -25 ! | +51 | +83 | +8 |
| **Q** | +159 ! | +65 ! | +263 | +217 | +74 |
| **W** | -11 | -23 | 0 | 0 | -107 |
| **E** | -58 | -92 | 0 | 0 | -59 |
| **E away** | -58 | -83 | 0 | 0 | -56 |
| **R** | +107 ! | +64 ! | +133 | +154 | +93 ! |

| braum \ braum | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | 0 | -47 | +12 | -8 | +52 | -107 |
| **Q** | +47 | 0 | +23 | -14 ! | +32 | -65 ! |
| **W** | -12 | -23 | 0 | -25 ! | 0 | -103 |
| **E** | +8 | +14 ! | +25 ! | 0 ! | +45 | -80 ! |
| **E away** | -52 | -32 | 0 | -45 | 0 | -99 |
| **R** | +107 | +65 ! | +103 | +80 ! | +99 | 0 ! |

| braum \ kite | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | +22 ! | -29 ! | +53 | +77 ! | +50 | -167 ! |
| **Q** | +42 ! | -28 ! | +93 ! | +88 ! | +42 | -151 ! |
| **W** | -14 | -30 | 0 | 0 | 0 | -102 |
| **E** | +3 | -22 | +65 | +74 | +50 | -120 ! |
| **E away** | -56 | -83 ! | 0 | +6 ! | 0 | -177 |
| **R** | +120 ! | +70 ! | +135 | +110 ! | +105 ! | -5 ! |

| braum \ sable | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | +28 ! | -47 | +53 | +78 ! | -131 |
| **Q** | +48 ! | -46 | +93 ! | +78 ! | -142 |
| **W** | -12 | -79 | 0 | 0 | -142 |
| **E** | +8 | -29 | +65 | +62 ! | -137 ! |
| **E away** | -50 | -97 | 0 | 0 ! | -162 ! |
| **R** | +119 ! | -18 ! | +133 | +106 ! | -113 ! |

| braum \ vex | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | +11 ! | -59 | +51 ! | +1 | -122 ! |
| **Q** | +62 | +25 | +90 ! | +36 | -102 |
| **W** | -9 | -57 | 0 | -11 | -123 |
| **E** | +13 | +8 | +64 | +25 ! | -56 |
| **E away** | -52 | -42 | 0 | -53 ! | -20 |
| **R** | +110 | +55 | +131 | +110 ! | -66 |

| braum \ mira | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | +24 ! | -29 ! | +52 | +77 | -1 |
| **Q** | +43 ! | -28 ! | +92 ! | +96 | +8 |
| **W** | -12 | -27 | 0 | 0 | -66 |
| **E** | +4 | -16 | +64 | +77 | -7 |
| **E away** | -53 | -83 ! | 0 | 0 | -53 |
| **R** | +116 ! | +69 ! | +131 | +131 | +55 |

| kite \ kite | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | 0 ! | -59 ! | +49 | +64 | +64 | -215 ! |
| **Q** | +59 ! | 0 ! | +98 | +116 | +95 ! | -160 ! |
| **W** | -49 | -98 | 0 | 0 | 0 | -233 |
| **E** | -64 | -116 | 0 | 0 | 0 | -223 |
| **E away** | -64 | -95 ! | 0 | 0 | 0 | -201 |
| **R** | +215 ! | +160 ! | +233 | +223 | +201 | 0 ! |

| kite \ sable | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | +6 ! | -67 ! | +49 | +64 ! | -154 ! |
| **Q** | +65 ! | +13 ! | +98 | +123 ! | -131 ! |
| **W** | -45 | -131 | 0 | 0 | -206 |
| **E** | -58 | -103 ! | 0 | 0 ! | -191 |
| **E away** | -58 | -73 | 0 | 0 ! | -171 |
| **R** | +216 ! | +153 ! | +233 | +263 ! | +5 ! |

| kite \ vex | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | -11 ! | -52 ! | +47 | -1 | -144 ! |
| **Q** | +45 ! | +26 ! | +94 | +50 | -88 ! |
| **W** | -45 | -120 | 0 | -55 | -206 |
| **E** | -70 | -80 ! | 0 | -85 | -124 |
| **E away** | -53 | -54 | 0 | -59 ! | -12 |
| **R** | +193 ! | +160 ! | +224 | +201 | +46 ! |

| kite \ mira | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | +2 ! | -48 ! | +48 | +63 | -10 ! |
| **Q** | +60 ! | +28 ! | +96 | +121 | +42 ! |
| **W** | -46 | -86 | 0 | 0 | -66 |
| **E** | -61 | -104 | 0 | 0 | -63 |
| **E away** | -61 | -66 | 0 | 0 | -58 |
| **R** | +209 ! | +165 ! | +229 | +258 | +190 ! |

| sable \ sable | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | 0 ! | -71 ! | +45 | +58 ! | -156 ! |
| **Q** | +71 ! | 0 | +129 | +107 ! | -125 |
| **W** | -45 | -129 | 0 | 0 | -203 |
| **E** | -58 ! | -107 ! | 0 | 0 ! | -203 ! |
| **R** | +156 ! | +125 | +203 | +203 ! | 0 |

| sable \ vex | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | -18 ! | -59 ! | +42 | -30 | -148 ! |
| **Q** | +54 | +35 | +127 | +59 ! | -76 |
| **W** | -45 | -120 | 0 | -55 | -203 |
| **E** | -73 ! | -91 ! | 0 | -68 ! | -203 ! |
| **R** | +133 | +138 | +200 | +150 ! | +87 |

| sable \ mira | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | -4 ! | -52 ! | +44 | +57 | -19 ! |
| **Q** | +66 ! | +18 ! | +127 | +127 | +30 |
| **W** | -46 | -84 | 0 | 0 | -65 |
| **E** | -61 ! | -90 ! | 0 | 0 | -114 ! |
| **R** | +151 ! | +134 ! | +200 | +200 | +121 |

| vex \ vex | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | 0 | -76 | +43 | -11 | -130 ! |
| **Q** | +76 | 0 | +115 | +45 | -90 |
| **W** | -43 | -115 | 0 | -52 | -200 |
| **E** | +11 | -45 | +52 | 0 | -119 ! |
| **R** | +130 ! | +90 | +200 | +119 ! | 0 |

| vex \ mira | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | +13 ! | -36 ! | +45 | +72 | -1 |
| **Q** | +53 ! | -18 ! | +118 | +112 | +13 |
| **W** | -44 | -84 | 0 | 0 | -64 |
| **E** | +24 | -41 | +53 | +83 | +5 |
| **R** | +141 ! | +92 ! | +200 | +200 | +124 |

| mira \ mira | basic | Q | W | E | R |
|---|---:|---:|---:|---:|---:|
| **basic** | 0 ! | -48 ! | +45 | +60 | -14 ! |
| **Q** | +48 ! | 0 ! | +84 | +108 | +16 ! |
| **W** | -45 | -84 | 0 | 0 | -64 |
| **E** | -60 | -108 | 0 | 0 | -69 |
| **R** | +14 ! | -16 ! | +64 | +69 | 0 |

### Frame advantage of every hit

Ticks of 33 ms. "Ahead" is how much earlier than the foe the attacker can act again. Several numbers: it depends on the distance, or on when the guard was pressed. For sure: it lands before the other one can press anything, if he is in reach.

| Hit | Lands on | Damage | Ahead on hit | Ahead when jinwoo blocks | Ahead when braum blocks | Ahead when kite blocks | Ahead when sable blocks | Ahead when vex blocks | Ahead when mira blocks | Then lands for sure | The foe hit by it lands for sure |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| jinwoo basic | 6 | 80 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | nothing | nothing |
| jinwoo Q #1 | 5 | 44 | -51 | -51 | -51 | -51 | -51 | -51 | -51 | nothing | he goes on hitting |
| jinwoo Q #2 | 14 | 44 | -42 | -42 | -42 | -42 | -42 | -42 | -42 | nothing | he goes on hitting |
| jinwoo Q #3 | 23 | 44 | -33 | -33 | -33 | -33 | -33 | -33 | -33 | nothing | he goes on hitting |
| jinwoo Q #4 | 32 | 44 | -24 | -24 | -24 | -24 | -24 | -24 | -24 | nothing | he goes on hitting |
| jinwoo Q #5 | 48 | 160 | -8 | -8 | -8 | -8 | -8 | -8 | -8 | nothing | jinwoo basic, Q; braum Q, E; kite basic, Q; sable basic; vex basic, Q, E; mira basic, Q |
| jinwoo R | 12 to 31 | 154 | -11 to 0 | -11 to 0 | -11 to 0 | -11 to 0 | -11 to 0 | -11 to 0 | -11 to 0 | nothing | nothing |
| braum basic | 9 | 74 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | nothing | nothing |
| braum Q | 6 | 124 | -5 | -5 | -5 | -5 | -5 | -5 | -5 | nothing | braum E |
| braum E | 3 to 11 | 77 | +9 | -5 | -5 | -5 | -5 | -5 | -5 | Q | nothing |
| braum R | 17 | 131 | -4 | never blocked | never blocked | never blocked | never blocked | never blocked | never blocked | nothing | braum E |
| kite basic | 6 to 14 | 61 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | nothing | nothing |
| kite Q | 6 to 19 | 116 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | nothing | nothing |
| kite R | 24 to 43 | 248 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | nothing | nothing |
| sable basic | 7 to 16 | 54 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | nothing | nothing |
| sable Q | 17 | 127 | 0 | never blocked | never blocked | never blocked | never blocked | never blocked | never blocked | nothing | nothing |
| sable R | 27 | 200 | +17 | never blocked | never blocked | never blocked | never blocked | never blocked | never blocked | basic | nothing |
| vex basic | 6 | 69 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | nothing | nothing |
| vex Q #1 | 5 | 72 | -14 | -14 | -14 | -14 | -14 | -14 | -14 | nothing | he goes on hitting |
| vex Q #2 | 14 | 72 | -5 | -5 | -5 | -5 | -5 | -5 | -5 | nothing | braum E |
| vex E | 7 | 80 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | nothing | nothing |
| vex R | 17 | 200 | 0 | never blocked | never blocked | never blocked | never blocked | never blocked | never blocked | nothing | nothing |
| mira basic | 6 to 13 | 58 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | nothing | nothing |
| mira Q | 6 to 16 | 108 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | nothing | nothing |

### Can a guard still answer after seeing it?

The last tick on which the guard may be pressed and still take the first hit. From tick 9 on a person can do it by looking (200 ms to react, 80 ms on the way). Before that it is a guess.

| Attack | Guard of | Distance | Last press for the first hit | By looking? | Last press for any hit | Presses in between that block nothing |
|---|---|---:|---:|---|---:|---:|
| jinwoo basic | jinwoo | 1.8 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | jinwoo | 2.0 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | braum | 1.8 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | braum | 2.0 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | kite | 1.8 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | kite | 2.0 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | sable | 1.8 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | sable | 2.0 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | vex | 1.8 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | vex | 2.0 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | mira | 1.8 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | mira | 2.0 m | 6 | no, a guess | 6 | 0 |
| jinwoo Q | jinwoo | 1.8 m | 5 | no, a guess | 48 | 0 |
| jinwoo Q | jinwoo | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo Q | braum | 1.8 m | 5 | no, a guess | 48 | 0 |
| jinwoo Q | braum | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo Q | kite | 1.8 m | 5 | no, a guess | 48 | 19 |
| jinwoo Q | kite | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo Q | sable | 1.8 m | 5 | no, a guess | 48 | 19 |
| jinwoo Q | sable | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo Q | vex | 1.8 m | 5 | no, a guess | 48 | 19 |
| jinwoo Q | vex | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo Q | mira | 1.8 m | 5 | no, a guess | 48 | 19 |
| jinwoo Q | mira | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo R | jinwoo | 1.8 m | 12 | yes | 12 | 0 |
| jinwoo R | jinwoo | 15.0 m | 31 | yes | 31 | 0 |
| jinwoo R | braum | 1.8 m | 12 | yes | 12 | 0 |
| jinwoo R | braum | 15.0 m | 31 | yes | 31 | 0 |
| jinwoo R | kite | 1.8 m | 12 | yes | 12 | 0 |
| jinwoo R | kite | 15.0 m | 31 | yes | 31 | 0 |
| jinwoo R | sable | 1.8 m | 12 | yes | 12 | 0 |
| jinwoo R | sable | 15.0 m | 31 | yes | 31 | 0 |
| jinwoo R | vex | 1.8 m | 12 | yes | 12 | 0 |
| jinwoo R | vex | 15.0 m | 31 | yes | 31 | 0 |
| jinwoo R | mira | 1.8 m | 12 | yes | 12 | 0 |
| jinwoo R | mira | 15.0 m | 31 | yes | 31 | 0 |
| braum basic | jinwoo | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | jinwoo | 2.2 m | 9 | yes | 9 | 0 |
| braum basic | braum | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | braum | 2.2 m | 9 | yes | 9 | 0 |
| braum basic | kite | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | kite | 2.2 m | 9 | yes | 9 | 0 |
| braum basic | sable | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | sable | 2.2 m | 9 | yes | 9 | 0 |
| braum basic | vex | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | vex | 2.2 m | 9 | yes | 9 | 0 |
| braum basic | mira | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | mira | 2.2 m | 9 | yes | 9 | 0 |
| braum Q | jinwoo | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | jinwoo | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum Q | braum | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | braum | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum Q | kite | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | kite | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum Q | sable | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | sable | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum Q | vex | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | vex | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum Q | mira | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | mira | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum E | jinwoo | 1.8 m | 4 | no, a guess | 4 | 0 |
| braum E | jinwoo | 5.0 m | 11 | yes | 11 | 0 |
| braum E | braum | 1.8 m | 4 | no, a guess | 4 | 0 |
| braum E | braum | 5.0 m | 11 | yes | 11 | 0 |
| braum E | kite | 1.8 m | 4 | no, a guess | 4 | 0 |
| braum E | kite | 5.0 m | 11 | yes | 11 | 0 |
| braum E | sable | 1.8 m | 4 | no, a guess | 4 | 0 |
| braum E | sable | 5.0 m | 11 | yes | 11 | 0 |
| braum E | vex | 1.8 m | 4 | no, a guess | 4 | 0 |
| braum E | vex | 5.0 m | 11 | yes | 11 | 0 |
| braum E | mira | 1.8 m | 4 | no, a guess | 4 | 0 |
| braum E | mira | 5.0 m | 11 | yes | 11 | 0 |
| braum R | jinwoo | 1.8 m | none | no, a guess | none | 18 |
| braum R | jinwoo | 7.0 m | none | no, a guess | none | 18 |
| braum R | braum | 1.8 m | none | no, a guess | none | 18 |
| braum R | braum | 7.0 m | none | no, a guess | none | 18 |
| braum R | kite | 1.8 m | none | no, a guess | none | 18 |
| braum R | kite | 7.0 m | none | no, a guess | none | 18 |
| braum R | sable | 1.8 m | none | no, a guess | none | 18 |
| braum R | sable | 7.0 m | none | no, a guess | none | 18 |
| braum R | vex | 1.8 m | none | no, a guess | none | 18 |
| braum R | vex | 7.0 m | none | no, a guess | none | 18 |
| braum R | mira | 1.8 m | none | no, a guess | none | 18 |
| braum R | mira | 7.0 m | none | no, a guess | none | 18 |
| kite basic | jinwoo | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite basic | jinwoo | 7.0 m | 14 | yes | 14 | 0 |
| kite basic | braum | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite basic | braum | 7.0 m | 14 | yes | 14 | 0 |
| kite basic | kite | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite basic | kite | 7.0 m | 14 | yes | 14 | 0 |
| kite basic | sable | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite basic | sable | 7.0 m | 14 | yes | 14 | 0 |
| kite basic | vex | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite basic | vex | 7.0 m | 14 | yes | 14 | 0 |
| kite basic | mira | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite basic | mira | 7.0 m | 14 | yes | 14 | 0 |
| kite Q | jinwoo | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite Q | jinwoo | 10.0 m | 19 | yes | 19 | 0 |
| kite Q | braum | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite Q | braum | 10.0 m | 19 | yes | 19 | 0 |
| kite Q | kite | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite Q | kite | 10.0 m | 19 | yes | 19 | 0 |
| kite Q | sable | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite Q | sable | 10.0 m | 19 | yes | 19 | 0 |
| kite Q | vex | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite Q | vex | 10.0 m | 19 | yes | 19 | 0 |
| kite Q | mira | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite Q | mira | 10.0 m | 19 | yes | 19 | 0 |
| kite R | jinwoo | 1.8 m | 25 | yes | 25 | 0 |
| kite R | jinwoo | 14.0 m | 43 | yes | 43 | 0 |
| kite R | braum | 1.8 m | 25 | yes | 25 | 0 |
| kite R | braum | 14.0 m | 43 | yes | 43 | 0 |
| kite R | kite | 1.8 m | 25 | yes | 25 | 0 |
| kite R | kite | 14.0 m | 43 | yes | 43 | 0 |
| kite R | sable | 1.8 m | 25 | yes | 25 | 0 |
| kite R | sable | 14.0 m | 43 | yes | 43 | 0 |
| kite R | vex | 1.8 m | 25 | yes | 25 | 0 |
| kite R | vex | 14.0 m | 43 | yes | 43 | 0 |
| kite R | mira | 1.8 m | 25 | yes | 25 | 0 |
| kite R | mira | 14.0 m | 43 | yes | 43 | 0 |
| sable basic | jinwoo | 1.8 m | 9 | yes | 9 | 0 |
| sable basic | jinwoo | 6.0 m | 16 | yes | 16 | 0 |
| sable basic | braum | 1.8 m | 9 | yes | 9 | 0 |
| sable basic | braum | 6.0 m | 16 | yes | 16 | 0 |
| sable basic | kite | 1.8 m | 9 | yes | 9 | 0 |
| sable basic | kite | 6.0 m | 16 | yes | 16 | 0 |
| sable basic | sable | 1.8 m | 9 | yes | 9 | 0 |
| sable basic | sable | 6.0 m | 16 | yes | 16 | 0 |
| sable basic | vex | 1.8 m | 9 | yes | 9 | 0 |
| sable basic | vex | 6.0 m | 16 | yes | 16 | 0 |
| sable basic | mira | 1.8 m | 9 | yes | 9 | 0 |
| sable basic | mira | 6.0 m | 16 | yes | 16 | 0 |
| sable Q | jinwoo | 1.8 m | none | no, a guess | none | 18 |
| sable Q | jinwoo | 8.0 m | none | no, a guess | none | 18 |
| sable Q | braum | 1.8 m | none | no, a guess | none | 18 |
| sable Q | braum | 8.0 m | none | no, a guess | none | 18 |
| sable Q | kite | 1.8 m | none | no, a guess | none | 18 |
| sable Q | kite | 8.0 m | none | no, a guess | none | 18 |
| sable Q | sable | 1.8 m | none | no, a guess | none | 18 |
| sable Q | sable | 8.0 m | none | no, a guess | none | 18 |
| sable Q | vex | 1.8 m | none | no, a guess | none | 18 |
| sable Q | vex | 8.0 m | none | no, a guess | none | 18 |
| sable Q | mira | 1.8 m | none | no, a guess | none | 18 |
| sable Q | mira | 8.0 m | none | no, a guess | none | 18 |
| sable R | jinwoo | 1.8 m | none | no, a guess | none | 28 |
| sable R | jinwoo | 13.0 m | none | no, a guess | none | 28 |
| sable R | braum | 1.8 m | none | no, a guess | none | 28 |
| sable R | braum | 13.0 m | none | no, a guess | none | 28 |
| sable R | kite | 1.8 m | none | no, a guess | none | 28 |
| sable R | kite | 13.0 m | none | no, a guess | none | 28 |
| sable R | sable | 1.8 m | none | no, a guess | none | 28 |
| sable R | sable | 13.0 m | none | no, a guess | none | 28 |
| sable R | vex | 1.8 m | none | no, a guess | none | 28 |
| sable R | vex | 13.0 m | none | no, a guess | none | 28 |
| sable R | mira | 1.8 m | none | no, a guess | none | 28 |
| sable R | mira | 13.0 m | none | no, a guess | none | 28 |
| vex basic | jinwoo | 1.8 m | 6 | no, a guess | 6 | 0 |
| vex basic | jinwoo | 1.9 m | 6 | no, a guess | 6 | 0 |
| vex basic | braum | 1.8 m | 6 | no, a guess | 6 | 0 |
| vex basic | braum | 1.9 m | 6 | no, a guess | 6 | 0 |
| vex basic | kite | 1.8 m | 6 | no, a guess | 6 | 0 |
| vex basic | kite | 1.9 m | 6 | no, a guess | 6 | 0 |
| vex basic | sable | 1.8 m | 6 | no, a guess | 6 | 0 |
| vex basic | sable | 1.9 m | 6 | no, a guess | 6 | 0 |
| vex basic | vex | 1.8 m | 6 | no, a guess | 6 | 0 |
| vex basic | vex | 1.9 m | 6 | no, a guess | 6 | 0 |
| vex basic | mira | 1.8 m | 6 | no, a guess | 6 | 0 |
| vex basic | mira | 1.9 m | 6 | no, a guess | 6 | 0 |
| vex Q | jinwoo | 1.8 m | 5 | no, a guess | 14 | 0 |
| vex Q | jinwoo | 2.5 m | 5 | no, a guess | 14 | 0 |
| vex Q | braum | 1.8 m | 5 | no, a guess | 14 | 0 |
| vex Q | braum | 2.5 m | 5 | no, a guess | 14 | 0 |
| vex Q | kite | 1.8 m | 5 | no, a guess | 14 | 3 |
| vex Q | kite | 2.5 m | 5 | no, a guess | 14 | 3 |
| vex Q | sable | 1.8 m | 5 | no, a guess | 14 | 3 |
| vex Q | sable | 2.5 m | 5 | no, a guess | 14 | 3 |
| vex Q | vex | 1.8 m | 5 | no, a guess | 14 | 3 |
| vex Q | vex | 2.5 m | 5 | no, a guess | 14 | 3 |
| vex Q | mira | 1.8 m | 5 | no, a guess | 14 | 3 |
| vex Q | mira | 2.5 m | 5 | no, a guess | 14 | 3 |
| vex E | jinwoo | 1.8 m | 7 | no, a guess | 7 | 0 |
| vex E | jinwoo | 6.0 m | 7 | no, a guess | 7 | 0 |
| vex E | braum | 1.8 m | 7 | no, a guess | 7 | 0 |
| vex E | braum | 6.0 m | 7 | no, a guess | 7 | 0 |
| vex E | kite | 1.8 m | 7 | no, a guess | 7 | 0 |
| vex E | kite | 6.0 m | 7 | no, a guess | 7 | 0 |
| vex E | sable | 1.8 m | 7 | no, a guess | 7 | 0 |
| vex E | sable | 6.0 m | 7 | no, a guess | 7 | 0 |
| vex E | vex | 1.8 m | 7 | no, a guess | 7 | 0 |
| vex E | vex | 6.0 m | 7 | no, a guess | 7 | 0 |
| vex E | mira | 1.8 m | 7 | no, a guess | 7 | 0 |
| vex E | mira | 6.0 m | 7 | no, a guess | 7 | 0 |
| vex R | jinwoo | 1.8 m | none | no, a guess | none | 18 |
| vex R | jinwoo | 6.0 m | none | no, a guess | none | 18 |
| vex R | braum | 1.8 m | none | no, a guess | none | 18 |
| vex R | braum | 6.0 m | none | no, a guess | none | 18 |
| vex R | kite | 1.8 m | none | no, a guess | none | 18 |
| vex R | kite | 6.0 m | none | no, a guess | none | 18 |
| vex R | sable | 1.8 m | none | no, a guess | none | 18 |
| vex R | sable | 6.0 m | none | no, a guess | none | 18 |
| vex R | vex | 1.8 m | none | no, a guess | none | 18 |
| vex R | vex | 6.0 m | none | no, a guess | none | 18 |
| vex R | mira | 1.8 m | none | no, a guess | none | 18 |
| vex R | mira | 6.0 m | none | no, a guess | none | 18 |
| mira basic | jinwoo | 1.8 m | 8 | no, a guess | 8 | 0 |
| mira basic | jinwoo | 5.5 m | 13 | yes | 13 | 0 |
| mira basic | braum | 1.8 m | 8 | no, a guess | 8 | 0 |
| mira basic | braum | 5.5 m | 13 | yes | 13 | 0 |
| mira basic | kite | 1.8 m | 8 | no, a guess | 8 | 0 |
| mira basic | kite | 5.5 m | 13 | yes | 13 | 0 |
| mira basic | sable | 1.8 m | 8 | no, a guess | 8 | 0 |
| mira basic | sable | 5.5 m | 13 | yes | 13 | 0 |
| mira basic | vex | 1.8 m | 8 | no, a guess | 8 | 0 |
| mira basic | vex | 5.5 m | 13 | yes | 13 | 0 |
| mira basic | mira | 1.8 m | 8 | no, a guess | 8 | 0 |
| mira basic | mira | 5.5 m | 13 | yes | 13 | 0 |
| mira Q | jinwoo | 1.8 m | 7 | no, a guess | 7 | 0 |
| mira Q | jinwoo | 8.0 m | 16 | yes | 16 | 0 |
| mira Q | braum | 1.8 m | 7 | no, a guess | 7 | 0 |
| mira Q | braum | 8.0 m | 16 | yes | 16 | 0 |
| mira Q | kite | 1.8 m | 7 | no, a guess | 7 | 0 |
| mira Q | kite | 8.0 m | 16 | yes | 16 | 0 |
| mira Q | sable | 1.8 m | 7 | no, a guess | 7 | 0 |
| mira Q | sable | 8.0 m | 16 | yes | 16 | 0 |
| mira Q | vex | 1.8 m | 7 | no, a guess | 7 | 0 |
| mira Q | vex | 8.0 m | 16 | yes | 16 | 0 |
| mira Q | mira | 1.8 m | 7 | no, a guess | 7 | 0 |
| mira Q | mira | 8.0 m | 16 | yes | 16 | 0 |
| mira R | jinwoo | 1.8 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | jinwoo | 10.0 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | braum | 1.8 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | braum | 10.0 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | kite | 1.8 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | kite | 10.0 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | sable | 1.8 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | sable | 10.0 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | vex | 1.8 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | vex | 10.0 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | mira | 1.8 m | none | it does not even hit someone who stands there | none | 0 |
| mira R | mira | 10.0 m | none | it does not even hit someone who stands there | none | 0 |

### Who can still hit someone who just walks away?

The foe walks straight away from the press on, and does nothing else. The furthest distance from which at least one hit lands.

| Attack | jinwoo walks away | braum walks away | kite walks away | sable walks away | vex walks away | mira walks away | Reach |
|---|---:|---:|---:|---:|---:|---:|---:|
| jinwoo basic | 2.0 m | 2.0 m | 2.0 m | 2.0 m | 2.0 m | 2.0 m | 2.0 m |
| jinwoo Q | 1.7 m | 1.8 m | 1.7 m | 1.7 m | 1.6 m | 1.7 m | 3.2 m |
| jinwoo R | 11.7 m | 12.3 m | 11.8 m | 12.2 m | 11.3 m | 12.0 m | 15.0 m |
| braum basic | 2.2 m | 2.2 m | 2.2 m | 2.2 m | 2.1 m | 2.2 m | 2.2 m |
| braum Q | 1.9 m | 2.0 m | 1.9 m | 2.0 m | 1.8 m | 1.9 m | 3.2 m |
| braum E | 2.9 m | 3.1 m | 3.0 m | 3.1 m | 2.8 m | 3.0 m | 5.0 m |
| braum R | **never** | **never** | **never** | **never** | **never** | **never** | 7.0 m |
| kite basic | 7.0 m | 7.0 m | 7.0 m | 7.0 m | 7.0 m | 7.0 m | 7.0 m |
| kite Q | 7.1 m | 7.5 m | 7.2 m | 7.4 m | 6.9 m | 7.3 m | 10.0 m |
| kite R | 6.7 m | 7.5 m | 6.9 m | 7.3 m | 6.3 m | 7.2 m | 14.0 m |
| sable basic | 6.0 m | 6.0 m | 6.0 m | 6.0 m | 6.0 m | 6.0 m | 6.0 m |
| sable Q | 4.7 m | 5.0 m | 4.7 m | 4.9 m | 4.5 m | 4.8 m | 8.0 m |
| sable R | **never** | **never** | **never** | **never** | **never** | **never** | 13.0 m |
| vex basic | 1.9 m | 1.9 m | 1.9 m | 1.9 m | 1.9 m | 1.9 m | 1.9 m |
| vex Q | 1.4 m | 1.5 m | 1.4 m | 1.4 m | 1.3 m | 1.4 m | 2.5 m |
| vex E | 6.0 m | 6.0 m | 6.0 m | 6.0 m | 6.0 m | 6.0 m | 6.0 m |
| vex R | **never** | **never** | **never** | **never** | **never** | **never** | 6.0 m |
| mira basic | 5.5 m | 5.5 m | 5.5 m | 5.5 m | 5.5 m | 5.5 m | 5.5 m |
| mira Q | 5.7 m | 6.0 m | 5.7 m | 5.9 m | 5.5 m | 5.8 m | 8.0 m |
| mira R | **never** | **never** | **never** | **never** | **never** | **never** | 10.0 m |

### Every pair

Shares of all plain meetings, first / second. Blocked, stopped and wasted count what happened to that one's own button. Wasted: it hits when nobody answers, and here it hit nothing.

| Pair | Ahead % | Damage | Blocked % | Stopped % | Wasted % |
|---|---:|---:|---:|---:|---:|
| jinwoo basic x jinwoo basic | 0 / 0 | 80 / 80 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo Q | 0 / 100 | 80 / 308 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo W | 11 / 0 | 9 / 0 | 88 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo E | 88 / 0 | 70 / 0 | 0 / 0 | 0 / 0 | 11 / 0 |
| jinwoo basic x jinwoo E away | 60 / 0 | 48 / 0 | 0 / 0 | 0 / 0 | 39 / 0 |
| jinwoo basic x jinwoo R | 0 / 100 | 64 / 154 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo Q | 0 / 0 | 277 / 277 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo W | 65 / 0 | 123 / 0 | 76 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo E | 63 / 0 | 98 / 0 | 0 / 0 | 0 / 0 | 19 / 0 |
| jinwoo Q x jinwoo E away | 59 / 0 | 99 / 0 | 0 / 0 | 0 / 0 | 40 / 0 |
| jinwoo Q x jinwoo R | 60 / 40 | 185 / 154 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo R | 0 / 34 | 0 / 53 | 0 / 65 | 0 / 0 | 0 / 0 |
| jinwoo E x jinwoo E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x jinwoo E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x jinwoo R | 0 / 87 | 0 / 134 | 0 / 0 | 0 / 0 | 0 / 12 |
| jinwoo E away x jinwoo E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x jinwoo R | 0 / 78 | 0 / 121 | 0 / 0 | 0 / 0 | 0 / 21 |
| jinwoo R x jinwoo R | 0 / 0 | 154 / 154 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum basic | 0 / 0 | 74 / 74 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum Q | 0 / 100 | 74 / 124 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum W | 14 / 0 | 10 / 0 | 85 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum E | 0 / 100 | 74 / 77 | 0 / 0 | 25 / 0 | 0 / 0 |
| jinwoo basic x braum E away | 82 / 0 | 61 / 0 | 0 / 0 | 0 / 0 | 17 / 0 |
| jinwoo basic x braum R | 3 / 96 | 17 / 126 | 0 / 0 | 0 / 0 | 75 / 3 |
| jinwoo Q x braum basic | 100 / 0 | 287 / 74 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x braum Q | 100 / 0 | 257 / 124 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x braum W | 83 / 0 | 163 / 0 | 73 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x braum E | 47 / 52 | 110 / 77 | 0 / 0 | 55 / 0 | 19 / 0 |
| jinwoo Q x braum E away | 50 / 0 | 83 / 0 | 0 / 0 | 0 / 0 | 49 / 0 |
| jinwoo Q x braum R | 54 / 45 | 162 / 131 | 0 / 0 | 0 / 0 | 20 / 0 |
| jinwoo W x braum basic | 0 / 14 | 0 / 10 | 0 / 85 | 0 / 0 | 0 / 0 |
| jinwoo W x braum Q | 0 / 16 | 0 / 20 | 0 / 83 | 0 / 0 | 0 / 0 |
| jinwoo W x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x braum E | 0 / 28 | 0 / 22 | 0 / 71 | 0 / 0 | 0 / 0 |
| jinwoo W x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x braum R | 0 / 100 | 0 / 131 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x braum basic | 0 / 92 | 0 / 68 | 0 / 0 | 0 / 0 | 0 / 7 |
| jinwoo E x braum Q | 0 / 50 | 0 / 62 | 0 / 0 | 0 / 0 | 0 / 31 |
| jinwoo E x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x braum E | 0 / 93 | 0 / 72 | 0 / 0 | 22 / 0 | 0 / 6 |
| jinwoo E x braum E away | 0 / 11 | 0 / 9 | 0 / 0 | 5 / 0 | 0 / 0 |
| jinwoo E x braum R | 0 / 79 | 0 / 104 | 0 / 0 | 0 / 0 | 0 / 20 |
| jinwoo E away x braum basic | 0 / 53 | 0 / 39 | 0 / 0 | 0 / 0 | 0 / 46 |
| jinwoo E away x braum Q | 0 / 39 | 0 / 48 | 0 / 0 | 0 / 0 | 0 / 60 |
| jinwoo E away x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x braum E | 0 / 60 | 0 / 46 | 0 / 0 | 0 / 0 | 0 / 39 |
| jinwoo E away x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x braum R | 0 / 78 | 0 / 102 | 0 / 0 | 0 / 0 | 0 / 21 |
| jinwoo R x braum basic | 100 / 0 | 152 / 59 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum Q | 100 / 0 | 152 / 74 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum W | 40 / 0 | 60 / 0 | 60 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum E | 78 / 21 | 119 / 46 | 0 / 0 | 12 / 0 | 21 / 0 |
| jinwoo R x braum E away | 79 / 0 | 120 / 0 | 0 / 0 | 0 / 0 | 20 / 0 |
| jinwoo R x braum R | 56 / 21 | 86 / 88 | 0 / 0 | 0 / 0 | 43 / 0 |
| jinwoo basic x kite basic | 100 / 0 | 85 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x kite Q | 0 / 100 | 85 / 116 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x kite W | 62 / 0 | 53 / 0 | 37 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x kite E | 97 / 0 | 83 / 0 | 0 / 0 | 0 / 0 | 2 / 0 |
| jinwoo basic x kite E away | 71 / 0 | 60 / 0 | 0 / 0 | 0 / 0 | 28 / 0 |
| jinwoo basic x kite R | 0 / 100 | 68 / 248 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x kite basic | 75 / 25 | 220 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x kite Q | 60 / 40 | 176 / 116 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x kite W | 96 / 0 | 267 / 0 | 33 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x kite E | 73 / 0 | 134 / 0 | 0 / 0 | 0 / 0 | 12 / 0 |
| jinwoo Q x kite E away | 55 / 0 | 99 / 0 | 0 / 0 | 0 / 0 | 44 / 0 |
| jinwoo Q x kite R | 40 / 60 | 176 / 248 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x kite basic | 0 / 21 | 0 / 12 | 0 / 78 | 0 / 0 | 0 / 0 |
| jinwoo W x kite Q | 0 / 24 | 0 / 28 | 0 / 75 | 0 / 0 | 0 / 0 |
| jinwoo W x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x kite R | 0 / 39 | 0 / 96 | 0 / 60 | 0 / 0 | 0 / 0 |
| jinwoo E x kite basic | 0 / 100 | 0 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x kite Q | 0 / 90 | 0 / 105 | 0 / 0 | 0 / 0 | 0 / 9 |
| jinwoo E x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x kite R | 0 / 75 | 0 / 186 | 0 / 0 | 0 / 0 | 0 / 24 |
| jinwoo E away x kite basic | 0 / 100 | 0 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x kite Q | 0 / 77 | 0 / 89 | 0 / 0 | 0 / 0 | 0 / 22 |
| jinwoo E away x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x kite R | 0 / 76 | 0 / 189 | 0 / 0 | 0 / 0 | 0 / 23 |
| jinwoo R x kite basic | 100 / 0 | 159 / 48 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x kite Q | 100 / 0 | 159 / 96 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x kite W | 86 / 0 | 138 / 0 | 13 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x kite E | 89 / 0 | 141 / 0 | 0 / 0 | 0 / 0 | 10 / 0 |
| jinwoo R x kite E away | 79 / 0 | 126 / 0 | 0 / 0 | 0 / 0 | 20 / 0 |
| jinwoo R x kite R | 0 / 100 | 159 / 248 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x sable basic | 100 / 0 | 85 / 54 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x sable Q | 0 / 100 | 85 / 127 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x sable W | 62 / 0 | 53 / 0 | 37 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x sable E | 100 / 0 | 85 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x sable R | 3 / 96 | 68 / 192 | 0 / 0 | 6 / 0 | 0 / 3 |
| jinwoo Q x sable basic | 75 / 25 | 220 / 54 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x sable Q | 60 / 40 | 176 / 127 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x sable W | 96 / 0 | 267 / 0 | 33 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x sable E | 60 / 0 | 176 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x sable R | 16 / 83 | 95 / 200 | 0 / 0 | 45 / 0 | 18 / 0 |
| jinwoo W x sable basic | 0 / 21 | 0 / 11 | 0 / 78 | 0 / 0 | 0 / 0 |
| jinwoo W x sable Q | 0 / 100 | 0 / 127 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x sable W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x sable R | 0 / 100 | 0 / 200 | 0 / 0 | 59 / 0 | 0 / 0 |
| jinwoo E x sable basic | 0 / 100 | 0 / 54 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x sable Q | 0 / 48 | 0 / 61 | 0 / 0 | 0 / 0 | 0 / 51 |
| jinwoo E x sable W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x sable R | 0 / 67 | 0 / 135 | 0 / 0 | 10 / 0 | 0 / 32 |
| jinwoo E away x sable basic | 0 / 100 | 0 / 54 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x sable Q | 0 / 58 | 0 / 74 | 0 / 0 | 0 / 0 | 0 / 41 |
| jinwoo E away x sable W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x sable R | 0 / 54 | 0 / 108 | 0 / 0 | 8 / 0 | 0 / 45 |
| jinwoo R x sable basic | 100 / 0 | 156 / 43 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x sable Q | 100 / 0 | 156 / 105 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x sable W | 86 / 0 | 135 / 0 | 13 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x sable E | 100 / 0 | 156 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x sable R | 6 / 93 | 117 / 187 | 0 / 0 | 11 / 0 | 24 / 0 |
| jinwoo basic x vex basic | 100 / 0 | 81 / 69 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x vex Q | 0 / 100 | 81 / 144 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x vex W | 62 / 0 | 50 / 0 | 37 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x vex E | 100 / 0 | 81 / 80 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x vex R | 0 / 100 | 81 / 200 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x vex basic | 100 / 0 | 315 / 69 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x vex Q | 100 / 0 | 298 / 108 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x vex W | 96 / 0 | 257 / 0 | 33 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x vex E | 94 / 5 | 278 / 80 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x vex R | 50 / 50 | 212 / 200 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x vex basic | 0 / 11 | 0 / 8 | 0 / 88 | 0 / 0 | 0 / 0 |
| jinwoo W x vex Q | 0 / 32 | 0 / 33 | 0 / 85 | 0 / 0 | 0 / 0 |
| jinwoo W x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x vex E | 0 / 12 | 0 / 10 | 0 / 87 | 0 / 0 | 0 / 0 |
| jinwoo W x vex R | 0 / 100 | 0 / 200 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x vex basic | 0 / 86 | 0 / 59 | 0 / 0 | 0 / 0 | 0 / 13 |
| jinwoo E x vex Q | 0 / 55 | 0 / 60 | 0 / 0 | 0 / 0 | 0 / 25 |
| jinwoo E x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x vex E | 0 / 98 | 0 / 78 | 0 / 0 | 0 / 0 | 0 / 1 |
| jinwoo E x vex R | 0 / 59 | 0 / 119 | 0 / 0 | 0 / 0 | 0 / 40 |
| jinwoo E away x vex basic | 0 / 58 | 0 / 40 | 0 / 0 | 0 / 0 | 0 / 41 |
| jinwoo E away x vex Q | 0 / 56 | 0 / 60 | 0 / 0 | 0 / 0 | 0 / 43 |
| jinwoo E away x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x vex E | 0 / 48 | 0 / 38 | 0 / 0 | 0 / 0 | 0 / 51 |
| jinwoo E away x vex R | 0 / 7 | 0 / 14 | 0 / 0 | 0 / 0 | 0 / 92 |
| jinwoo R x vex basic | 100 / 0 | 154 / 55 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x vex Q | 100 / 0 | 154 / 86 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x vex W | 86 / 0 | 133 / 0 | 13 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x vex E | 100 / 0 | 154 / 57 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x vex R | 0 / 100 | 154 / 200 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x mira basic | 100 / 0 | 83 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x mira Q | 0 / 100 | 83 / 108 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x mira W | 62 / 0 | 51 / 0 | 37 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x mira E | 100 / 0 | 83 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x mira R | 57 / 42 | 83 / 74 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x mira basic | 75 / 25 | 217 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x mira Q | 60 / 40 | 173 / 108 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x mira W | 96 / 0 | 263 / 0 | 33 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x mira E | 75 / 0 | 217 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x mira R | 52 / 38 | 173 / 99 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x mira basic | 0 / 20 | 0 / 11 | 0 / 79 | 0 / 0 | 0 / 0 |
| jinwoo W x mira Q | 0 / 21 | 0 / 23 | 0 / 78 | 0 / 0 | 0 / 0 |
| jinwoo W x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x mira R | 0 / 78 | 0 / 107 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x mira basic | 0 / 100 | 0 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x mira Q | 0 / 85 | 0 / 92 | 0 / 0 | 0 / 0 | 0 / 14 |
| jinwoo E x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x mira R | 0 / 62 | 0 / 59 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x mira basic | 0 / 100 | 0 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x mira Q | 0 / 77 | 0 / 83 | 0 / 0 | 0 / 0 | 0 / 22 |
| jinwoo E away x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x mira R | 0 / 60 | 0 / 56 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x mira basic | 100 / 0 | 154 / 46 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x mira Q | 100 / 0 | 154 / 90 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x mira W | 86 / 0 | 133 / 0 | 13 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x mira E | 100 / 0 | 154 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x mira R | 83 / 16 | 154 / 60 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum basic | 0 / 0 | 68 / 68 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum Q | 0 / 100 | 68 / 115 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum W | 17 / 0 | 12 / 0 | 82 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum E | 0 / 100 | 68 / 76 | 0 / 0 | 31 / 0 | 0 / 0 |
| braum basic x braum E away | 76 / 0 | 52 / 0 | 0 / 0 | 0 / 0 | 23 / 0 |
| braum basic x braum R | 3 / 96 | 16 / 124 | 0 / 0 | 0 / 0 | 75 / 3 |
| braum Q x braum Q | 0 / 0 | 115 / 115 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x braum W | 20 / 0 | 23 / 0 | 80 / 0 | 0 / 0 | 0 / 0 |
| braum Q x braum E | 53 / 46 | 61 / 76 | 0 / 0 | 14 / 0 | 28 / 0 |
| braum Q x braum E away | 28 / 0 | 32 / 0 | 0 / 0 | 0 / 0 | 71 / 0 |
| braum Q x braum R | 0 / 100 | 63 / 129 | 0 / 0 | 0 / 0 | 19 / 0 |
| braum W x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x braum E | 0 / 33 | 0 / 25 | 0 / 66 | 0 / 0 | 0 / 0 |
| braum W x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x braum R | 0 / 100 | 0 / 103 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E x braum E | 22 / 22 | 58 / 58 | 0 / 0 | 5 / 5 | 22 / 22 |
| braum E x braum E away | 60 / 0 | 45 / 0 | 0 / 0 | 0 / 5 | 39 / 0 |
| braum E x braum R | 17 / 78 | 20 / 100 | 0 / 0 | 0 / 10 | 47 / 21 |
| braum E away x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x braum R | 0 / 77 | 0 / 99 | 0 / 0 | 0 / 0 | 0 / 22 |
| braum R x braum R | 0 / 0 | 129 / 129 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite basic | 100 / 0 | 78 / 56 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite Q | 0 / 100 | 78 / 107 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite W | 68 / 0 | 53 / 0 | 31 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite E | 99 / 0 | 77 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite E away | 64 / 0 | 50 / 0 | 0 / 0 | 0 / 0 | 35 / 0 |
| braum basic x kite R | 0 / 100 | 62 / 230 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x kite basic | 75 / 25 | 98 / 56 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x kite Q | 60 / 40 | 78 / 107 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x kite W | 71 / 0 | 93 / 0 | 28 / 0 | 0 / 0 | 0 / 0 |
| braum Q x kite E | 67 / 0 | 88 / 0 | 0 / 0 | 0 / 0 | 18 / 0 |
| braum Q x kite E away | 32 / 0 | 42 / 0 | 0 / 0 | 0 / 0 | 67 / 0 |
| braum Q x kite R | 0 / 100 | 78 / 230 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x kite basic | 0 / 25 | 0 / 14 | 0 / 75 | 0 / 0 | 0 / 0 |
| braum W x kite Q | 0 / 28 | 0 / 30 | 0 / 71 | 0 / 0 | 0 / 0 |
| braum W x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x kite R | 0 / 44 | 0 / 102 | 0 / 55 | 0 / 0 | 0 / 0 |
| braum E x kite basic | 75 / 25 | 59 / 56 | 0 / 0 | 0 / 9 | 0 / 0 |
| braum E x kite Q | 23 / 76 | 59 / 81 | 0 / 0 | 0 / 8 | 0 / 23 |
| braum E x kite W | 83 / 0 | 65 / 0 | 16 / 0 | 0 / 0 | 0 / 0 |
| braum E x kite E | 94 / 0 | 74 / 0 | 0 / 0 | 0 / 21 | 5 / 0 |
| braum E x kite E away | 64 / 0 | 50 / 0 | 0 / 0 | 0 / 0 | 35 / 0 |
| braum E x kite R | 27 / 72 | 47 / 167 | 0 / 0 | 0 / 19 | 0 / 27 |
| braum E away x kite basic | 0 / 100 | 0 / 56 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x kite Q | 0 / 78 | 0 / 83 | 0 / 0 | 0 / 0 | 0 / 21 |
| braum E away x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x kite E | 8 / 0 | 6 / 0 | 0 / 0 | 0 / 3 | 0 / 0 |
| braum E away x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x kite R | 0 / 77 | 0 / 177 | 0 / 0 | 0 / 0 | 0 / 22 |
| braum R x kite basic | 100 / 0 | 135 / 14 | 0 / 0 | 0 / 0 | 0 / 74 |
| braum R x kite Q | 80 / 6 | 108 / 37 | 0 / 0 | 0 / 0 | 0 / 64 |
| braum R x kite W | 100 / 0 | 135 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum R x kite E | 81 / 0 | 110 / 0 | 0 / 0 | 0 / 0 | 18 / 0 |
| braum R x kite E away | 78 / 0 | 105 / 0 | 0 / 0 | 0 / 0 | 21 / 0 |
| braum R x kite R | 40 / 46 | 101 / 106 | 0 / 0 | 0 / 0 | 0 / 53 |
| braum basic x sable basic | 100 / 0 | 78 / 50 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x sable Q | 0 / 100 | 78 / 125 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x sable W | 68 / 0 | 53 / 0 | 31 / 0 | 0 / 0 | 0 / 0 |
| braum basic x sable E | 100 / 0 | 78 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x sable R | 1 / 98 | 62 / 193 | 0 / 0 | 11 / 0 | 0 / 1 |
| braum Q x sable basic | 75 / 25 | 98 / 50 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x sable Q | 60 / 40 | 78 / 125 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x sable W | 71 / 0 | 93 / 0 | 28 / 0 | 0 / 0 | 0 / 0 |
| braum Q x sable E | 60 / 0 | 78 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x sable R | 0 / 100 | 54 / 197 | 0 / 0 | 9 / 0 | 18 / 0 |
| braum W x sable basic | 0 / 25 | 0 / 12 | 0 / 74 | 0 / 0 | 0 / 0 |
| braum W x sable Q | 0 / 100 | 0 / 79 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x sable W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x sable R | 0 / 100 | 0 / 142 | 0 / 0 | 54 / 0 | 0 / 0 |
| braum E x sable basic | 75 / 25 | 58 / 50 | 0 / 0 | 0 / 10 | 0 / 0 |
| braum E x sable Q | 26 / 73 | 62 / 91 | 0 / 0 | 0 / 10 | 0 / 26 |
| braum E x sable W | 83 / 0 | 65 / 0 | 16 / 0 | 0 / 0 | 0 / 0 |
| braum E x sable E | 80 / 0 | 62 / 0 | 0 / 0 | 0 / 3 | 0 / 0 |
| braum E x sable R | 12 / 87 | 34 / 172 | 0 / 0 | 10 / 4 | 15 / 12 |
| braum E away x sable basic | 0 / 100 | 0 / 50 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x sable Q | 0 / 77 | 0 / 97 | 0 / 0 | 0 / 0 | 0 / 22 |
| braum E away x sable W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x sable R | 0 / 82 | 0 / 162 | 0 / 0 | 11 / 0 | 0 / 17 |
| braum R x sable basic | 100 / 0 | 133 / 13 | 0 / 0 | 0 / 0 | 0 / 72 |
| braum R x sable Q | 80 / 20 | 106 / 125 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum R x sable W | 100 / 0 | 133 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum R x sable E | 80 / 0 | 106 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum R x sable R | 0 / 100 | 83 / 197 | 0 / 0 | 12 / 0 | 17 / 0 |
| braum basic x vex basic | 100 / 0 | 75 / 64 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x vex Q | 0 / 100 | 75 / 134 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x vex W | 68 / 0 | 51 / 0 | 31 / 0 | 0 / 0 | 0 / 0 |
| braum basic x vex E | 100 / 0 | 75 / 74 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x vex R | 0 / 100 | 75 / 197 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x vex basic | 100 / 0 | 126 / 64 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x vex Q | 25 / 75 | 126 / 100 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x vex W | 71 / 0 | 90 / 0 | 28 / 0 | 0 / 0 | 0 / 0 |
| braum Q x vex E | 88 / 11 | 110 / 74 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x vex R | 0 / 100 | 94 / 197 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x vex basic | 0 / 14 | 0 / 9 | 0 / 85 | 0 / 0 | 0 / 0 |
| braum W x vex Q | 0 / 100 | 0 / 57 | 0 / 83 | 0 / 0 | 0 / 0 |
| braum W x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x vex E | 0 / 15 | 0 / 11 | 0 / 84 | 0 / 0 | 0 / 0 |
| braum W x vex R | 0 / 100 | 0 / 123 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E x vex basic | 100 / 0 | 77 / 64 | 0 / 0 | 0 / 25 | 0 / 0 |
| braum E x vex Q | 57 / 42 | 77 / 68 | 0 / 0 | 0 / 28 | 0 / 22 |
| braum E x vex W | 83 / 0 | 64 / 0 | 16 / 0 | 0 / 0 | 0 / 0 |
| braum E x vex E | 86 / 13 | 66 / 40 | 0 / 0 | 0 / 25 | 0 / 45 |
| braum E x vex R | 42 / 57 | 57 / 113 | 0 / 0 | 0 / 26 | 0 / 42 |
| braum E away x vex basic | 0 / 81 | 0 / 52 | 0 / 0 | 0 / 0 | 0 / 18 |
| braum E away x vex Q | 0 / 40 | 0 / 42 | 0 / 0 | 0 / 0 | 0 / 59 |
| braum E away x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x vex E | 0 / 71 | 0 / 53 | 0 / 0 | 0 / 0 | 0 / 28 |
| braum E away x vex R | 0 / 10 | 0 / 20 | 0 / 0 | 0 / 0 | 0 / 89 |
| braum R x vex basic | 96 / 3 | 126 / 15 | 0 / 0 | 0 / 0 | 3 / 75 |
| braum R x vex Q | 44 / 55 | 131 / 75 | 0 / 0 | 0 / 0 | 0 / 17 |
| braum R x vex W | 100 / 0 | 131 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum R x vex E | 94 / 5 | 124 / 13 | 0 / 0 | 0 / 0 | 5 / 56 |
| braum R x vex R | 0 / 100 | 131 / 197 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x mira basic | 100 / 0 | 77 / 53 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x mira Q | 0 / 100 | 77 / 106 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x mira W | 68 / 0 | 52 / 0 | 31 / 0 | 0 / 0 | 0 / 0 |
| braum basic x mira E | 100 / 0 | 77 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x mira R | 54 / 46 | 77 / 78 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x mira basic | 75 / 25 | 96 / 53 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x mira Q | 60 / 40 | 77 / 106 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x mira W | 71 / 0 | 92 / 0 | 28 / 0 | 0 / 0 | 0 / 0 |
| braum Q x mira E | 75 / 0 | 96 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x mira R | 51 / 34 | 77 / 68 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x mira basic | 0 / 24 | 0 / 12 | 0 / 75 | 0 / 0 | 0 / 0 |
| braum W x mira Q | 0 / 25 | 0 / 27 | 0 / 74 | 0 / 0 | 0 / 0 |
| braum W x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x mira R | 0 / 76 | 0 / 66 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E x mira basic | 75 / 25 | 57 / 53 | 0 / 0 | 0 / 9 | 0 / 0 |
| braum E x mira Q | 26 / 73 | 61 / 77 | 0 / 0 | 0 / 10 | 0 / 26 |
| braum E x mira W | 83 / 0 | 64 / 0 | 16 / 0 | 0 / 0 | 0 / 0 |
| braum E x mira E | 100 / 0 | 77 / 0 | 0 / 0 | 0 / 14 | 0 / 0 |
| braum E x mira R | 46 / 44 | 57 / 65 | 0 / 0 | 0 / 3 | 0 / 0 |
| braum E away x mira basic | 0 / 100 | 0 / 53 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x mira Q | 0 / 78 | 0 / 83 | 0 / 0 | 0 / 0 | 0 / 21 |
| braum E away x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x mira R | 0 / 54 | 0 / 53 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum R x mira basic | 100 / 0 | 131 / 14 | 0 / 0 | 0 / 0 | 0 / 72 |
| braum R x mira Q | 80 / 6 | 104 / 35 | 0 / 0 | 0 / 0 | 0 / 66 |
| braum R x mira W | 100 / 0 | 131 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum R x mira E | 100 / 0 | 131 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum R x mira R | 69 / 19 | 104 / 48 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite basic | 0 / 0 | 64 / 64 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite Q | 0 / 100 | 64 / 123 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite W | 76 / 0 | 49 / 0 | 23 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite E | 100 / 0 | 64 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite E away | 100 / 0 | 64 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite R | 0 / 100 | 48 / 263 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x kite Q | 0 / 0 | 123 / 123 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x kite W | 80 / 0 | 98 / 0 | 20 / 0 | 0 / 0 | 0 / 0 |
| kite Q x kite E | 94 / 0 | 116 / 0 | 0 / 0 | 0 / 0 | 5 / 0 |
| kite Q x kite E away | 77 / 0 | 95 / 0 | 0 / 0 | 0 / 0 | 22 / 0 |
| kite Q x kite R | 0 / 100 | 102 / 263 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x kite R | 0 / 88 | 0 / 233 | 0 / 11 | 0 / 0 | 0 / 0 |
| kite E x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x kite R | 0 / 84 | 0 / 223 | 0 / 0 | 0 / 0 | 0 / 15 |
| kite E away x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x kite R | 0 / 76 | 0 / 201 | 0 / 0 | 0 / 0 | 0 / 23 |
| kite R x kite R | 0 / 0 | 263 / 263 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x sable basic | 100 / 0 | 64 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x sable Q | 0 / 100 | 64 / 131 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x sable W | 76 / 0 | 49 / 0 | 23 / 0 | 0 / 0 | 0 / 0 |
| kite basic x sable E | 100 / 0 | 64 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x sable R | 0 / 100 | 51 / 206 | 0 / 0 | 7 / 0 | 0 / 0 |
| kite Q x sable basic | 100 / 0 | 123 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x sable Q | 16 / 83 | 123 / 109 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x sable W | 80 / 0 | 98 / 0 | 20 / 0 | 0 / 0 | 0 / 0 |
| kite Q x sable E | 100 / 0 | 123 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x sable R | 0 / 100 | 74 / 206 | 0 / 0 | 8 / 0 | 22 / 0 |
| kite W x sable basic | 0 / 77 | 0 / 45 | 0 / 22 | 0 / 0 | 0 / 0 |
| kite W x sable Q | 0 / 100 | 0 / 131 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x sable W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x sable R | 0 / 100 | 0 / 206 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x sable basic | 0 / 100 | 0 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x sable Q | 0 / 78 | 0 / 103 | 0 / 0 | 0 / 0 | 0 / 21 |
| kite E x sable W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x sable R | 0 / 92 | 0 / 191 | 0 / 0 | 11 / 0 | 0 / 7 |
| kite E away x sable basic | 0 / 100 | 0 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x sable Q | 0 / 55 | 0 / 73 | 0 / 0 | 0 / 0 | 0 / 44 |
| kite E away x sable W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x sable R | 0 / 83 | 0 / 171 | 0 / 0 | 8 / 0 | 0 / 16 |
| kite R x sable basic | 100 / 0 | 263 / 46 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x sable Q | 100 / 0 | 263 / 109 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x sable W | 88 / 0 | 233 / 0 | 11 / 0 | 0 / 0 | 0 / 0 |
| kite R x sable E | 100 / 0 | 263 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x sable R | 67 / 32 | 176 / 171 | 0 / 0 | 21 / 0 | 32 / 0 |
| kite basic x vex basic | 0 / 100 | 62 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x vex Q | 25 / 75 | 62 / 114 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x vex W | 76 / 0 | 47 / 0 | 23 / 0 | 0 / 0 | 0 / 0 |
| kite basic x vex E | 25 / 75 | 62 / 63 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x vex R | 0 / 100 | 62 / 206 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x vex basic | 100 / 0 | 118 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x vex Q | 40 / 60 | 118 / 91 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x vex W | 80 / 0 | 94 / 0 | 20 / 0 | 0 / 0 | 0 / 0 |
| kite Q x vex E | 100 / 0 | 118 / 68 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x vex R | 0 / 100 | 118 / 206 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x vex basic | 0 / 62 | 0 / 45 | 0 / 37 | 0 / 0 | 0 / 0 |
| kite W x vex Q | 0 / 100 | 0 / 120 | 0 / 41 | 0 / 0 | 0 / 0 |
| kite W x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x vex E | 0 / 64 | 0 / 55 | 0 / 35 | 0 / 0 | 0 / 0 |
| kite W x vex R | 0 / 100 | 0 / 206 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x vex basic | 0 / 96 | 0 / 70 | 0 / 0 | 0 / 0 | 0 / 3 |
| kite E x vex Q | 0 / 65 | 0 / 80 | 0 / 0 | 0 / 0 | 0 / 20 |
| kite E x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x vex E | 0 / 100 | 0 / 85 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x vex R | 0 / 60 | 0 / 124 | 0 / 0 | 0 / 0 | 0 / 39 |
| kite E away x vex basic | 0 / 73 | 0 / 53 | 0 / 0 | 0 / 0 | 0 / 26 |
| kite E away x vex Q | 0 / 48 | 0 / 54 | 0 / 0 | 0 / 0 | 0 / 51 |
| kite E away x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x vex E | 0 / 69 | 0 / 59 | 0 / 0 | 0 / 0 | 0 / 30 |
| kite E away x vex R | 0 / 5 | 0 / 12 | 0 / 0 | 0 / 0 | 0 / 94 |
| kite R x vex basic | 100 / 0 | 252 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x vex Q | 100 / 0 | 252 / 91 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x vex W | 88 / 0 | 224 / 0 | 11 / 0 | 0 / 0 | 0 / 0 |
| kite R x vex E | 100 / 0 | 252 / 51 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x vex R | 100 / 0 | 252 / 206 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x mira basic | 100 / 0 | 63 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x mira Q | 0 / 100 | 63 / 111 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x mira W | 76 / 0 | 48 / 0 | 23 / 0 | 0 / 0 | 0 / 0 |
| kite basic x mira E | 100 / 0 | 63 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x mira R | 58 / 41 | 63 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x mira basic | 100 / 0 | 121 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x mira Q | 100 / 0 | 121 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x mira W | 80 / 0 | 96 / 0 | 20 / 0 | 0 / 0 | 0 / 0 |
| kite Q x mira E | 100 / 0 | 121 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x mira R | 80 / 19 | 121 / 78 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x mira basic | 0 / 76 | 0 / 46 | 0 / 24 | 0 / 0 | 0 / 0 |
| kite W x mira Q | 0 / 77 | 0 / 86 | 0 / 22 | 0 / 0 | 0 / 0 |
| kite W x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x mira R | 0 / 65 | 0 / 66 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x mira basic | 0 / 100 | 0 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x mira Q | 0 / 94 | 0 / 104 | 0 / 0 | 0 / 0 | 0 / 5 |
| kite E x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x mira R | 0 / 61 | 0 / 63 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x mira basic | 0 / 100 | 0 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x mira Q | 0 / 59 | 0 / 66 | 0 / 0 | 0 / 0 | 0 / 40 |
| kite E away x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x mira R | 0 / 58 | 0 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x mira basic | 100 / 0 | 258 / 48 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x mira Q | 100 / 0 | 258 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x mira W | 88 / 0 | 229 / 0 | 11 / 0 | 0 / 0 | 0 / 0 |
| kite R x mira E | 100 / 0 | 258 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite R x mira R | 100 / 0 | 258 / 67 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x sable basic | 0 / 0 | 58 / 58 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x sable Q | 0 / 100 | 58 / 129 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x sable W | 77 / 0 | 45 / 0 | 22 / 0 | 0 / 0 | 0 / 0 |
| sable basic x sable E | 100 / 0 | 58 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x sable R | 0 / 100 | 46 / 203 | 0 / 0 | 8 / 0 | 0 / 0 |
| sable Q x sable Q | 0 / 0 | 129 / 129 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x sable W | 100 / 0 | 129 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x sable E | 83 / 0 | 107 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x sable R | 0 / 100 | 77 / 203 | 0 / 0 | 8 / 0 | 23 / 0 |
| sable W x sable W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable W x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable W x sable R | 0 / 100 | 0 / 203 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x sable E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x sable R | 0 / 100 | 0 / 203 | 0 / 0 | 4 / 0 | 0 / 0 |
| sable R x sable R | 20 / 20 | 162 / 162 | 0 / 0 | 6 / 6 | 20 / 20 |
| sable basic x vex basic | 0 / 100 | 55 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x vex Q | 25 / 75 | 55 / 114 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x vex W | 77 / 0 | 42 / 0 | 22 / 0 | 0 / 0 | 0 / 0 |
| sable basic x vex E | 0 / 100 | 55 / 85 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x vex R | 0 / 100 | 55 / 203 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x vex basic | 100 / 0 | 127 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x vex Q | 40 / 60 | 127 / 91 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x vex W | 100 / 0 | 127 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x vex E | 100 / 0 | 127 / 68 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x vex R | 0 / 100 | 127 / 203 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable W x vex basic | 0 / 62 | 0 / 45 | 0 / 37 | 0 / 0 | 0 / 0 |
| sable W x vex Q | 0 / 100 | 0 / 120 | 0 / 41 | 0 / 0 | 0 / 0 |
| sable W x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable W x vex E | 0 / 64 | 0 / 55 | 0 / 35 | 0 / 0 | 0 / 0 |
| sable W x vex R | 0 / 100 | 0 / 203 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x vex basic | 0 / 100 | 0 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x vex Q | 0 / 60 | 0 / 91 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x vex E | 0 / 80 | 0 / 68 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x vex R | 0 / 100 | 0 / 203 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable R x vex basic | 96 / 3 | 192 / 58 | 0 / 0 | 0 / 6 | 3 / 0 |
| sable R x vex Q | 100 / 0 | 200 / 61 | 0 / 0 | 0 / 20 | 0 / 15 |
| sable R x vex W | 100 / 0 | 200 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable R x vex E | 91 / 8 | 183 / 33 | 0 / 0 | 0 / 7 | 8 / 20 |
| sable R x vex R | 44 / 55 | 200 / 112 | 0 / 0 | 0 / 25 | 0 / 44 |
| sable basic x mira basic | 0 / 100 | 57 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x mira Q | 0 / 100 | 57 / 109 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x mira W | 77 / 0 | 44 / 0 | 22 / 0 | 0 / 0 | 0 / 0 |
| sable basic x mira E | 100 / 0 | 57 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable basic x mira R | 31 / 68 | 57 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x mira basic | 100 / 0 | 127 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x mira Q | 100 / 0 | 127 / 109 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x mira W | 100 / 0 | 127 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x mira E | 100 / 0 | 127 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable Q x mira R | 69 / 25 | 105 / 75 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable W x mira basic | 0 / 76 | 0 / 46 | 0 / 24 | 0 / 0 | 0 / 0 |
| sable W x mira Q | 0 / 77 | 0 / 84 | 0 / 22 | 0 / 0 | 0 / 0 |
| sable W x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable W x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable W x mira R | 0 / 65 | 0 / 65 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x mira basic | 0 / 100 | 0 / 61 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x mira Q | 0 / 83 | 0 / 90 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable E x mira R | 0 / 80 | 0 / 114 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable R x mira basic | 100 / 0 | 200 / 48 | 0 / 0 | 0 / 7 | 0 / 0 |
| sable R x mira Q | 100 / 0 | 200 / 65 | 0 / 0 | 0 / 8 | 0 / 23 |
| sable R x mira W | 100 / 0 | 200 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| sable R x mira E | 100 / 0 | 200 / 0 | 0 / 0 | 0 / 9 | 0 / 0 |
| sable R x mira R | 100 / 0 | 200 / 78 | 0 / 0 | 0 / 4 | 0 / 0 |
| vex basic x vex basic | 0 / 0 | 70 / 70 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex basic x vex Q | 0 / 100 | 70 / 146 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex basic x vex W | 62 / 0 | 43 / 0 | 37 / 0 | 0 / 0 | 0 / 0 |
| vex basic x vex E | 0 / 100 | 70 / 81 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex basic x vex R | 0 / 100 | 70 / 200 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex Q x vex Q | 0 / 0 | 146 / 146 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex Q x vex W | 100 / 0 | 115 / 0 | 41 / 0 | 0 / 0 | 0 / 0 |
| vex Q x vex E | 83 / 16 | 126 / 81 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex Q x vex R | 0 / 100 | 109 / 200 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex W x vex W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex W x vex E | 0 / 64 | 0 / 52 | 0 / 35 | 0 / 0 | 0 / 0 |
| vex W x vex R | 0 / 100 | 0 / 200 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex E x vex E | 0 / 0 | 81 / 81 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex E x vex R | 0 / 100 | 81 / 200 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex R x vex R | 0 / 0 | 200 / 200 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex basic x mira basic | 100 / 0 | 72 / 59 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex basic x mira Q | 0 / 100 | 72 / 108 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex basic x mira W | 62 / 0 | 45 / 0 | 37 / 0 | 0 / 0 | 0 / 0 |
| vex basic x mira E | 100 / 0 | 72 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex basic x mira R | 57 / 42 | 72 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex Q x mira basic | 75 / 25 | 112 / 59 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex Q x mira Q | 60 / 40 | 90 / 108 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex Q x mira W | 100 / 0 | 118 / 0 | 41 / 0 | 0 / 0 | 0 / 0 |
| vex Q x mira E | 75 / 0 | 112 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex Q x mira R | 48 / 39 | 90 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex W x mira basic | 0 / 76 | 0 / 44 | 0 / 24 | 0 / 0 | 0 / 0 |
| vex W x mira Q | 0 / 77 | 0 / 84 | 0 / 22 | 0 / 0 | 0 / 0 |
| vex W x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex W x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex W x mira R | 0 / 65 | 0 / 64 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex E x mira basic | 100 / 0 | 83 / 59 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex E x mira Q | 0 / 100 | 66 / 108 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex E x mira W | 64 / 0 | 53 / 0 | 35 / 0 | 0 / 0 | 0 / 0 |
| vex E x mira E | 100 / 0 | 83 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex E x mira R | 51 / 40 | 66 / 60 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex R x mira basic | 100 / 0 | 200 / 59 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex R x mira Q | 100 / 0 | 200 / 108 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex R x mira W | 100 / 0 | 200 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex R x mira E | 100 / 0 | 200 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| vex R x mira R | 100 / 0 | 200 / 75 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira basic x mira basic | 0 / 0 | 60 / 60 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira basic x mira Q | 0 / 100 | 60 / 108 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira basic x mira W | 76 / 0 | 45 / 0 | 24 / 0 | 0 / 0 | 0 / 0 |
| mira basic x mira E | 100 / 0 | 60 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira basic x mira R | 57 / 42 | 60 / 74 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira Q x mira Q | 0 / 0 | 108 / 108 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira Q x mira W | 77 / 0 | 84 / 0 | 22 / 0 | 0 / 0 | 0 / 0 |
| mira Q x mira E | 100 / 0 | 108 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira Q x mira R | 48 / 46 | 90 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira W x mira W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira W x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira W x mira R | 0 / 65 | 0 / 64 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira E x mira E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira E x mira R | 0 / 66 | 0 / 69 | 0 / 0 | 0 / 0 | 0 / 0 |
| mira R x mira R | 38 / 38 | 39 / 39 | 0 / 0 | 0 / 0 | 0 / 0 |

<!-- end of played -->
