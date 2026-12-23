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

## Kite joins

She brought 87 new pairs and 29 new flags: 21 arrows of a dead Kite and 8 single ticks at an edge. All accepted, none of them is jank. The tables showed
one thing that was, and no flag had asked for it: **no fist and no shield bash ever reached someone who just walks away.** T-082 changed that, see the next part.
One more thing was seen: up close nobody can block an arrow by looking (last press on 7), from 7 m everyone can (14). That is its flight, and stays: it pays to keep away from the archer's feet, or right on them.

## A fist reaches who walks away

A blow landed up to 0.25 m past its reach. Jinwoo stands 6 ticks for his, Braum 9, and in that time the other one walks 1.2 to 1.8 m. So in ten seconds of chasing Kite, Braum landed nothing.

| Game | What happens when the target walks out of range during the windup |
|---|---|
| League | It lands. The windup only stops when the target gets [too far away](https://wiki.leagueoflegends.com/en-us/Basic_attack), is out of sight or dead, or the attacker does something else. The wiki gives no number, and we found none from Riot. Reach is counted [from edge to edge](https://wiki.leagueoflegends.com/en-us/Attack_range), 125 to 325 for melee |
| Dota | It lands. A melee blow misses only when the target is [more than 350 units past the reach](https://liquipedia.net/dota2/Attack_Range), and most melee heroes reach 150: so more than twice the reach again |
| Relay before | 0.25 m past a reach of 2.0 or 2.2 m, an eighth of it |
| **Relay now** | **2.0 m past it, for a hero's blow on a hero** (`HeroReleaseGraceMm`) |

**Why 2.0 m.** The slowest blow, Braum's, takes 10 steps of the victim, and the fastest hero walks 1,833 mm in them. So nobody just walks out, and it still is no lock: a dash gets away, and from Braum also a run with a
speed bonus. The number follows from the heroes: a hero with a longer windup or more speed shows up as the new flag `WalksOutOfIt`.

| Blow | Past its reach | Why |
|---|---|---|
| Hero on hero | 2.0 m | Above. Melee only: an arrow follows its target anyway |
| Hero on minion | 0.25 m, as before | Minions stand and fight, or walk towards you. Nobody has complained, and last hits stay exactly as they were measured |
| Hero on camp | 0.25 m, as before | A beast walks to you, not away, until it goes home, and then it should get away. T-068 changes the camps and may decide again |
| Hero on gate or core | does not matter | Neither of the two moves |
| Minion on anyone | 0.25 m, as before | You should be able to walk away from minions. Lanes stay as they are |
| Gates, cores, camps on anyone | no such number | Shots follow. A beast's slam looks at its own circle |

**What the animation has to do:** the victim can be 4 m away when the fist lands. The attacker has to be drawn lunging after him in the windup, or it looks like a hit through the air. In the rules he stands still.

### What it does to the balance

The bots of T-062 on open ground, sides swapped, wins in 100. Duels: 3,000 for each pair, give or take 2. Three against three: 40,000 fights of random teams of these three heroes; the number is how
often a team wins, averaged over everyone who plays that hero.

| Past the reach | Jinwoo beats Kite | Braum beats Kite | Jinwoo beats Braum | 3v3: Jinwoo | 3v3: Braum | 3v3: Kite |
|---|---:|---:|---:|---:|---:|---:|
| 0.25 m (before) | 38 | 1 | 57 | 42 | 43 | **65** |
| 0.75 m | 59 | 6 | 57 | 43 | 45 | **62** |
| 1.0 m | 69 | 10 | 57 | 44 | 46 | 60 |
| 1.5 m | 84 | 22 | 57 | 45 | 48 | 57 |
| **2.0 m (now)** | **84** | **27** | **57** | **45** | **49** | **56** |

At rank 3 it is the same within 2, only Jinwoo beats Kite 87 instead of 84. **In teams it brings the three closer together.** Kite was too strong before, and nobody is above 60 now. Two Jinwoos and a Braum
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

So nothing was changed. Should the duel matter, 100 more HP for Kite is the smallest counterweight, and brings her to the edge in teams. The bots only fight on open ground: no wall, no minions, no gate to run to.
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

**Size.** Three heroes are 153 pairs and 392,000 short matches, 10 seconds on GitHub's machine when nothing else runs there. Six are 561 pairs and 1.5 million, 30 seconds.

**What it leaves out.** Walls, brush, other heroes, minions and camps. More than one button each, so no combos, no second charge, nothing kept in
the buffer behind another cast. Ranks and shields. Cooldowns after the meeting, and an open guard that takes nothing. Of the angles only straight, the two edges and
what walking brings. The network: `relay-tools duel` measures that. "Lands for sure" looks at time only, not at reach.

## Verdicts by cause

Six heroes give about 180 pairs with a flag. Nobody can judge those one by one, and nobody has to: almost every flag comes from one button, whoever stands on the other side. So a verdict is
given for a flag and its cause.

| Flag | Its cause |
|---|---|
| A shot of the dead, too little warning, a stun that leads nowhere, a shove, a basic that is walked out of | The button that did it |
| A block that costs more | The guard |
| A stun or a slow that is not felt | The victim's button that holds him for so long. But a stun or slow under 0.4 s is to blame itself: any quick button hides most of it |
| Exactly one tick decides, and one of them walks or aims beside | `edge`: a few millimetres decide. For all pairs together, as long as one pair has at most 3 such ticks and no more than one whole button hangs on it. Beyond that the pair is a case of its own |
| Exactly one tick decides, and both fall or stun each other on it | `together`: the same tick, the same result for both. Fair |
| Everything else | The two buttons together |

**A verdict goes only as far as it says.** "13 ticks after the death" was judged, 14 is open again and shows up alone with its pair. It may not say more than what happens either, or the next bad case would hide in it.

**A dress rehearsal for six**, `matrix rehearse`: the three real heroes and three made up ones, one with a circle that strikes again and again around her, one with a blink, one with a long brace in place of a
heal. @@SIX@@ `MatrixTests.Ready_for_six` plays it on every check: under 60 verdicts and under 90 seconds.

## What it cannot see yet

Braum's Rampart (T-086) and Sable come next. What the kit does not know, the matrix cannot play, and these parts need more than a line in `Roster.cs`:

| Part | What is missing | What would go unnoticed today |
|---|---|---|
| **Walls** (Rampart) | Every meeting is on open ground, one against one, and nobody ever raises anything. Missing: scenes with a wall between the two, beside them and right behind the victim, and the wall going up under someone | A shot that goes through or stops too early. Someone pushed into the wall or shut in. A dash that ends inside of it. His own team standing in his way. A wall that decides by one tick whether an arrow passes. The way around for minions is not for this table at all |
| **Zones** | The made up one is a circle around herself and ends with her. A real zone lies somewhere, stays when she walks away, is stunned or dies, and can hold two at once. Missing: a place to aim at that is not the foe, and hits that belong to a cast that is over | Damage after her death would be called "from the dead" (broken) instead of "from the grave" (a verdict). Standing inside for how long, and whether one can walk out: the flag for that only knows basics. Two zones on one another |
| **Blinks** | Played as a dash of one tick, so it already works where nothing is in the way. Missing: over a wall, onto a spot that is taken by a third one, out of sight | Whether an attack in its windup loses the target or follows it (a fist reaches 2.0 m past its reach, an arrow follows any distance). A blink to a place that nobody may stand on |
| **Heals** | There is none in the rules, and no event for one. "Who comes out ahead" counts damage only | A heal looks like doing nothing, and its pairs like lost ones. Missing are also: a heal on someone at full health, one on the same tick as the last blow (who wins?), and the friend: every meeting has two people, and a heal, a shield on others and Rampart are made for a third |

So with Rampart come: the wall as a part that `Press`, `Causes` and `Exchange` know, about four scenes with a wall, and a third person in some of them. A flag of its own is worth it: "I stand in a wall or cannot get out".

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
| OneTickDecides | edge | 420 damage | accepted | Someone circles, walks off or aims beside, and on one tick the end of a reach, of a guard, of a dash or of a cone just touches him or just does not. Two edges meet, nothing is wrong. | Reach, cone and guard are drawn at their true size and on exactly their ticks. See the next table. |
| OneTickDecides | together | 420 damage | accepted | Both fall, or both are stunned, on the very same tick. One tick apart the earlier one wins. A race, and fair to both. | Both fall on that tick, neither one first. No hit pause that would hide who was first. |
| StunNotFelt | jinwoo R | 0 ticks lost | accepted | The dragon left on 27 and he stands in his own recovery until 44. A stun that late takes almost nothing from him. Stun him before 27 and you save yourself: that is the point of a long windup. | 27 is a visible turning point: before it he winds up, after it he is spent. The stun stars still show, or it looks like a bug. |
| SlowNotFelt | jinwoo R | 0 ticks slowed | accepted | He is held by his own kick for longer than Sweep's slow of 36 ticks lasts. Sweep still does its 155. | The slow mark on his feet waits until he may walk, on 45, and is not shown if nothing is left of it. |
| ShotFromTheGrave | jinwoo R | 1 ticks after the death | accepted | SPEC section 38: what is released stays. League and Dota do the same with what is in the air. | The dragon stays whole and bright after its master falls. It has left the body visibly on 27. |
| ShotFromTheGrave | kite basic | 8 ticks after the death | accepted | The same: an arrow that has left the bow finds its target. | The arrow leaves the string on 6, before she falls. Her own body lets go of the bow at once. |
| ShotFromTheGrave | kite Q | 10 ticks after the death | accepted | The same for Thread. | The streak starts at the bow on 6 and shows its whole length, so everyone sees that it is already on its way. |
| ShotFromTheGrave | kite R | 13 ticks after the death | accepted | The same for Rail. Whoever kills her before tick 24 stops it, after that he has to step aside. | The aiming line goes out at once when she dies before 24. When it stays, the shot is out. |

### What the single ticks ask of the animation

By hand, and not read by the command.

| Button | What has to be seen |
|---|---|
| jinwoo Q | The fists' cone has a hard edge where it ends. The cross lands on 48 |
| jinwoo W | The guard arc is drawn on exactly the ticks 0 to 5 and is gone on 6 |
| jinwoo E | The ribbon ends where he really is on each of the ticks 0 to 6 |
| jinwoo R | The dragon leaves the heel on 27 and is as wide as what hurts, 2.5 m. Who dies before that breaks off with no trace of a dragon |
| braum Q | The arc is drawn at its full 3.2 m on tick 6 with its true ends, so that a near miss looks like one |
| braum W | Shield up on 0 to 5. The brace from 6 on looks different from the open shield |
| braum E | The impact is where the two bodies meet, in the run and not at the end. Two charges share one impact and stagger the same way back. A charge that misses stops visibly on 11 |
| kite Q | The streak is 1 m wide, as wide as what hurts, and ends visibly at 10 m |
| kite W | The arc is there on 0 to 5 only |
| kite E | She lands on tick 7 |
| kite R | A clear snap of the string on 24. A stun before it tears the line |

## Played

<!-- played: do not edit, relay-tools matrix writes this -->

153 pairs, 392,079 matches.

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
| **basic** | 0 | -285 | +62 | +100 | +76 | -220 ! |
| **Q** | +285 | 0 ! | +315 | +123 | +124 | -67 ! |
| **W** | -62 | -315 | 0 | 0 | 0 | -270 |
| **E** | -100 | -123 | 0 | 0 | 0 | -232 |
| **E away** | -76 | -124 | 0 | 0 | 0 | -234 |
| **R** | +220 ! | +67 ! | +270 | +232 | +234 | 0 ! |

| jinwoo \ braum | basic | Q | W | E | E away |
|---|---:|---:|---:|---:|---:|
| **basic** | +8 | -55 | +64 | 0 | +91 ! |
| **Q** | +295 | +191 | +290 | +48 | +111 |
| **W** | -62 | -110 ! | 0 | -83 | 0 |
| **E** | -92 | -77 ! | 0 | -93 | -11 ! |
| **E away** | -59 | -61 | 0 | -60 | 0 |
| **R** | +226 | +207 ! | +249 | +155 ! | +236 |

| jinwoo \ kite | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | +24 ! | -45 ! | +62 | +100 | +86 | -230 ! |
| **Q** | +184 ! | +63 ! | +315 | +158 ! | +117 | -102 ! |
| **W** | -58 | -116 | 0 | 0 | 0 | -275 |
| **E** | -76 | -131 | 0 | 0 | 0 | -233 |
| **E away** | -76 | -112 | 0 | 0 | 0 | -236 |
| **R** | +239 ! | +179 ! | +270 | +237 | +234 | -10 ! |

| braum \ braum | basic | Q | W | E | E away |
|---|---:|---:|---:|---:|---:|
| **basic** | 0 | -63 | +60 | -8 | +78 |
| **Q** | +63 | 0 | +105 ! | -16 ! | +44 |
| **W** | -60 | -105 ! | 0 | -76 | 0 |
| **E** | +8 | +16 ! | +76 | 0 ! | +60 |
| **E away** | -78 | -44 | 0 | -60 | 0 |

| braum \ kite | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | +16 ! | -53 ! | +62 | +92 | +70 | -236 ! |
| **Q** | +40 ! | -52 ! | +110 ! | +105 ! | +49 | -217 ! |
| **W** | -53 | -106 | 0 | 0 | 0 | -252 |
| **E** | -1 | -35 | +83 | +94 | +64 | -165 ! |
| **E away** | -76 | -113 ! | 0 | +8 ! | 0 | -239 |

| kite \ kite | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | 0 ! | -69 ! | +58 | +76 | +76 | -253 ! |
| **Q** | +69 ! | 0 ! | +116 | +137 | +112 ! | -189 ! |
| **W** | -58 | -116 | 0 | 0 | 0 | -275 |
| **E** | -76 | -137 | 0 | 0 | 0 | -263 |
| **E away** | -76 | -112 ! | 0 | 0 | 0 | -237 |
| **R** | +253 ! | +189 ! | +275 | +263 | +237 | 0 ! |

### Frame advantage of every hit

Ticks of 33 ms. "Ahead" is how much earlier than the foe the attacker can act again. Several numbers: it depends on the distance, or on when the guard was pressed. For sure: it lands before the other one can press anything, if he is in reach.

| Hit | Lands on | Damage | Ahead on hit | Ahead when jinwoo blocks | Ahead when braum blocks | Ahead when kite blocks | Then lands for sure | The foe hit by it lands for sure |
|---|---|---:|---:|---:|---:|---:|---|---|
| jinwoo basic | 6 | 100 | 0 | 0 | 0 | 0 | nothing | nothing |
| jinwoo Q #1 | 5 | 55 | -51 | -51 | -51 | -51 | nothing | he goes on hitting |
| jinwoo Q #2 | 14 | 55 | -42 | -42 | -42 | -42 | nothing | he goes on hitting |
| jinwoo Q #3 | 23 | 55 | -33 | -33 | -33 | -33 | nothing | he goes on hitting |
| jinwoo Q #4 | 32 | 55 | -24 | -24 | -24 | -24 | nothing | he goes on hitting |
| jinwoo Q #5 | 48 | 200 | -8 | -8 | -8 | -8 | nothing | jinwoo basic, Q; braum Q, E; kite basic, Q |
| jinwoo R | 27 to 45 | 300 | -17 to 0 | -17 to 0 | -17 to 0 | -17 to 0 | nothing | nothing |
| braum basic | 9 | 92 | 0 | 0 | 0 | 0 | nothing | nothing |
| braum Q | 6 | 155 | -5 | -5 | -5 | -5 | nothing | braum E |
| braum E | 3 to 11 | 100 | +9 | -5 | -5 | -5 | Q | nothing |
| kite basic | 6 to 14 | 76 | 0 | 0 | 0 | 0 | nothing | nothing |
| kite Q | 6 to 19 | 145 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | nothing | nothing |
| kite R | 24 to 43 | 310 | -5 to 0 | -5 to 0 | -5 to 0 | -5 to 0 | nothing | nothing |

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
| jinwoo Q | jinwoo | 1.8 m | 5 | no, a guess | 48 | 19 |
| jinwoo Q | jinwoo | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo Q | braum | 1.8 m | 5 | no, a guess | 48 | 19 |
| jinwoo Q | braum | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo Q | kite | 1.8 m | 5 | no, a guess | 48 | 19 |
| jinwoo Q | kite | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo R | jinwoo | 1.8 m | 27 | yes | 27 | 0 |
| jinwoo R | jinwoo | 15.0 m | 45 | yes | 45 | 0 |
| jinwoo R | braum | 1.8 m | 27 | yes | 27 | 0 |
| jinwoo R | braum | 15.0 m | 45 | yes | 45 | 0 |
| jinwoo R | kite | 1.8 m | 27 | yes | 27 | 0 |
| jinwoo R | kite | 15.0 m | 45 | yes | 45 | 0 |
| braum basic | jinwoo | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | jinwoo | 2.2 m | 9 | yes | 9 | 0 |
| braum basic | braum | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | braum | 2.2 m | 9 | yes | 9 | 0 |
| braum basic | kite | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | kite | 2.2 m | 9 | yes | 9 | 0 |
| braum Q | jinwoo | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | jinwoo | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum Q | braum | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | braum | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum Q | kite | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | kite | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum E | jinwoo | 1.8 m | 4 | no, a guess | 4 | 0 |
| braum E | jinwoo | 5.0 m | 11 | yes | 11 | 0 |
| braum E | braum | 1.8 m | 4 | no, a guess | 4 | 0 |
| braum E | braum | 5.0 m | 11 | yes | 11 | 0 |
| braum E | kite | 1.8 m | 4 | no, a guess | 4 | 0 |
| braum E | kite | 5.0 m | 11 | yes | 11 | 0 |
| kite basic | jinwoo | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite basic | jinwoo | 7.0 m | 14 | yes | 14 | 0 |
| kite basic | braum | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite basic | braum | 7.0 m | 14 | yes | 14 | 0 |
| kite basic | kite | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite basic | kite | 7.0 m | 14 | yes | 14 | 0 |
| kite Q | jinwoo | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite Q | jinwoo | 10.0 m | 19 | yes | 19 | 0 |
| kite Q | braum | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite Q | braum | 10.0 m | 19 | yes | 19 | 0 |
| kite Q | kite | 1.8 m | 7 | no, a guess | 7 | 0 |
| kite Q | kite | 10.0 m | 19 | yes | 19 | 0 |
| kite R | jinwoo | 1.8 m | 25 | yes | 25 | 0 |
| kite R | jinwoo | 14.0 m | 43 | yes | 43 | 0 |
| kite R | braum | 1.8 m | 25 | yes | 25 | 0 |
| kite R | braum | 14.0 m | 43 | yes | 43 | 0 |
| kite R | kite | 1.8 m | 25 | yes | 25 | 0 |
| kite R | kite | 14.0 m | 43 | yes | 43 | 0 |

### Who can still hit someone who just walks away?

The foe walks straight away from the press on, and does nothing else. The furthest distance from which at least one hit lands.

| Attack | jinwoo walks away | braum walks away | kite walks away | Reach |
|---|---:|---:|---:|---:|
| jinwoo basic | 2.0 m | 2.0 m | 2.0 m | 2.0 m |
| jinwoo Q | 1.7 m | 1.8 m | 1.7 m | 3.2 m |
| jinwoo R | 9.2 m | 10.0 m | 9.3 m | 15.0 m |
| braum basic | 2.2 m | 2.2 m | 2.2 m | 2.2 m |
| braum Q | 1.9 m | 2.0 m | 1.9 m | 3.2 m |
| braum E | 2.9 m | 3.1 m | 3.0 m | 5.0 m |
| kite basic | 7.0 m | 7.0 m | 7.0 m | 7.0 m |
| kite Q | 7.1 m | 7.5 m | 7.2 m | 10.0 m |
| kite R | 6.7 m | 7.5 m | 6.9 m | 14.0 m |

### Every flagged pair

| Pair | Flag | Times | Simplest scene | Verdict |
|---|---|---:|---|---|
| jinwoo basic x jinwoo R | OneTickDecides | 1 | 7.5 m, the second aims 45 degrees beside, the second presses 1 later, seen on tick 1: 300 damage | accepted |
| jinwoo Q x jinwoo Q | OneTickDecides | 1 | 1.8 m, both at 35% HP, both press on tick 0, seen on tick 0: 200 damage | accepted |
| jinwoo Q x jinwoo R | OneTickDecides | 1 | 1.8 m, both at 35% HP, the second presses 21 later, seen on tick 21: 200 damage | accepted |
| jinwoo R x jinwoo R | OneTickDecides | 1 | 1.8 m, both at 35% HP, both press on tick 0, seen on tick 0: 420 damage | accepted |
| jinwoo R x jinwoo R | ShotFromTheGrave | 12 | 7.5 m, both at 35% HP, the first presses 1 later, seen on tick 30: 1 ticks after the death | accepted |
| jinwoo basic x braum E away | OneTickDecides | 1 | 2.0 m, walking away / closer, the first presses 1 later, seen on tick 1: 100 damage | accepted |
| jinwoo W x braum Q | OneTickDecides | 1 | 3.2 m, walking stands / around, both press on tick 0, seen on tick 0: 155 damage | accepted |
| jinwoo E x braum Q | OneTickDecides | 2 | 4.5 m, walking closer / away, both press on tick 0, seen on tick 0: 155 damage | accepted |
| jinwoo E x braum E away | OneTickDecides | 1 | 4.5 m, walking stands / around, the second presses 4 later, seen on tick 4: 100 damage | accepted |
| jinwoo R x braum Q | SlowNotFelt | 180 | 1.0 m, both press on tick 0, seen on tick 6: 0 ticks slowed | accepted |
| jinwoo R x braum E | StunNotFelt | 123 | 5.0 m, the second presses 20 later, seen on tick 27: 0 ticks lost | accepted |
| jinwoo basic x kite basic | ShotFromTheGrave | 1 | 1.8 m, both at 1 HP, both press on tick 0, seen on tick 7: 1 ticks after the death | accepted |
| jinwoo basic x kite Q | ShotFromTheGrave | 1 | 1.8 m, both at 1 HP, both press on tick 0, seen on tick 7: 1 ticks after the death | accepted |
| jinwoo basic x kite R | ShotFromTheGrave | 1 | 1.8 m, both at 1 HP, the first presses 18 later, seen on tick 25: 1 ticks after the death | accepted |
| jinwoo Q x kite basic | ShotFromTheGrave | 2 | 1.8 m, both at 1 HP, the first presses 1 later, seen on tick 7: 1 ticks after the death | accepted |
| jinwoo Q x kite Q | ShotFromTheGrave | 2 | 1.8 m, both at 1 HP, the first presses 1 later, seen on tick 7: 1 ticks after the death | accepted |
| jinwoo Q x kite E | OneTickDecides | 2 | 1.8 m, the first aims 40 degrees beside, the first presses 4 later, seen on tick 4: 420 damage | accepted |
| jinwoo Q x kite R | ShotFromTheGrave | 2 | 1.8 m, both at 1 HP, the first presses 19 later, seen on tick 25: 1 ticks after the death | accepted |
| jinwoo R x kite basic | ShotFromTheGrave | 18 | 7.5 m, both at 1 HP, the second presses 15 later, seen on tick 33: 6 ticks after the death | accepted |
| jinwoo R x kite Q | ShotFromTheGrave | 30 | 10.0 m, both at 1 HP, the second presses 11 later, seen on tick 37: 10 ticks after the death | accepted |
| jinwoo R x kite R | ShotFromTheGrave | 49 | 14.0 m, both at 1 HP, both press on tick 0, seen on tick 44: 4 ticks after the death | accepted |
| braum Q x braum W | OneTickDecides | 1 | 3.2 m, walking around / stands, both press on tick 0, seen on tick 0: 100 damage | accepted |
| braum Q x braum E | OneTickDecides | 2 | 5.0 m, walking closer / away, both press on tick 0, seen on tick 0: 100 damage | accepted |
| braum E x braum E | OneTickDecides | 3 | 1.0 m, both press on tick 0, seen on tick 0: 100 damage | accepted |
| braum basic x kite basic | ShotFromTheGrave | 2 | 2.0 m, both at 1 HP, the second presses 2 later, seen on tick 10: 1 ticks after the death | accepted |
| braum basic x kite Q | ShotFromTheGrave | 1 | 2.0 m, both at 1 HP, the second presses 3 later, seen on tick 10: 1 ticks after the death | accepted |
| braum basic x kite R | ShotFromTheGrave | 1 | 2.0 m, both at 1 HP, the first presses 15 later, seen on tick 25: 1 ticks after the death | accepted |
| braum Q x kite basic | ShotFromTheGrave | 2 | 2.0 m, both at 1 HP, both press on tick 0, seen on tick 8: 2 ticks after the death | accepted |
| braum Q x kite Q | ShotFromTheGrave | 1 | 2.0 m, both at 1 HP, both press on tick 0, seen on tick 7: 1 ticks after the death | accepted |
| braum Q x kite W | OneTickDecides | 1 | 3.2 m, walking around / stands, both press on tick 0, seen on tick 0: 155 damage | accepted |
| braum Q x kite E | OneTickDecides | 1 | 3.8 m, walking stands / around, the first presses 13 later, seen on tick 13: 155 damage | accepted |
| braum Q x kite R | ShotFromTheGrave | 1 | 2.0 m, both at 1 HP, the first presses 18 later, seen on tick 25: 1 ticks after the death | accepted |
| braum E x kite R | OneTickDecides | 2 | 7.0 m, walking closer / closer, the first presses 12 later, seen on tick 12: 310 damage | accepted |
| braum E away x kite Q | OneTickDecides | 1 | 2.0 m, walking around / stands, the first presses 6 later, seen on tick 6: 145 damage | accepted |
| braum E away x kite E | OneTickDecides | 1 | 3.8 m, walking around / stands, the first presses 5 later, seen on tick 5: 100 damage | accepted |
| kite basic x kite basic | ShotFromTheGrave | 32 | 6.8 m, both at 1 HP, the first presses 1 later, seen on tick 15: 1 ticks after the death | accepted |
| kite basic x kite Q | ShotFromTheGrave | 27 | 5.0 m, both at 1 HP, both press on tick 0, seen on tick 12: 1 ticks after the death | accepted |
| kite basic x kite R | ShotFromTheGrave | 32 | 6.8 m, both at 1 HP, the first presses 10 later, seen on tick 32: 8 ticks after the death | accepted |
| kite Q x kite Q | ShotFromTheGrave | 26 | 5.0 m, both at 1 HP, the first presses 1 later, seen on tick 12: 1 ticks after the death | accepted |
| kite Q x kite E away | OneTickDecides | 1 | 5.0 m, walking closer / away, the second presses 13 later, seen on tick 13: 145 damage | accepted |
| kite Q x kite R | ShotFromTheGrave | 36 | 10.0 m, both at 1 HP, the first presses 5 later, seen on tick 37: 13 ticks after the death | accepted |
| kite R x kite R | ShotFromTheGrave | 32 | 6.8 m, both at 1 HP, the first presses 1 later, seen on tick 33: 1 ticks after the death | accepted |

### Every pair

Shares of all plain meetings, first / second. Blocked, stopped and wasted count what happened to that one's own button. Wasted: it hits when nobody answers, and here it hit nothing.

| Pair | Ahead % | Damage | Blocked % | Stopped % | Wasted % |
|---|---:|---:|---:|---:|---:|
| jinwoo basic x jinwoo basic | 0 / 0 | 100 / 100 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo Q | 0 / 100 | 100 / 385 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo W | 62 / 0 | 62 / 0 | 37 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo E | 100 / 0 | 100 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo E away | 76 / 0 | 76 / 0 | 0 / 0 | 0 / 0 | 23 / 0 |
| jinwoo basic x jinwoo R | 0 / 100 | 80 / 300 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo Q | 0 / 0 | 346 / 346 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo W | 96 / 0 | 315 / 0 | 33 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo E | 63 / 0 | 123 / 0 | 0 / 0 | 0 / 0 | 19 / 0 |
| jinwoo Q x jinwoo E away | 59 / 0 | 124 / 0 | 0 / 0 | 0 / 0 | 40 / 0 |
| jinwoo Q x jinwoo R | 52 / 47 | 232 / 300 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo R | 0 / 90 | 0 / 270 | 0 / 9 | 0 / 0 | 0 / 0 |
| jinwoo E x jinwoo E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x jinwoo E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x jinwoo R | 0 / 77 | 0 / 232 | 0 / 0 | 0 / 0 | 0 / 22 |
| jinwoo E away x jinwoo E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x jinwoo R | 0 / 78 | 0 / 234 | 0 / 0 | 0 / 0 | 0 / 21 |
| jinwoo R x jinwoo R | 0 / 0 | 300 / 300 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum basic | 100 / 0 | 100 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum Q | 0 / 100 | 100 / 155 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum W | 85 / 0 | 64 / 0 | 15 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum E | 0 / 0 | 100 / 100 | 0 / 0 | 25 / 0 | 0 / 0 |
| jinwoo basic x braum E away | 91 / 0 | 91 / 0 | 0 / 0 | 0 / 0 | 8 / 0 |
| jinwoo Q x braum basic | 100 / 0 | 387 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x braum Q | 100 / 0 | 346 / 155 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x braum W | 97 / 0 | 290 / 0 | 24 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x braum E | 47 / 52 | 148 / 100 | 0 / 0 | 55 / 0 | 19 / 0 |
| jinwoo Q x braum E away | 50 / 0 | 111 / 0 | 0 / 0 | 0 / 0 | 49 / 0 |
| jinwoo W x braum basic | 0 / 68 | 0 / 62 | 0 / 31 | 0 / 0 | 0 / 0 |
| jinwoo W x braum Q | 0 / 71 | 0 / 110 | 0 / 28 | 0 / 0 | 0 / 0 |
| jinwoo W x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x braum E | 0 / 83 | 0 / 83 | 0 / 16 | 0 / 0 | 0 / 0 |
| jinwoo W x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x braum basic | 0 / 100 | 0 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x braum Q | 0 / 50 | 0 / 77 | 0 / 0 | 0 / 0 | 0 / 31 |
| jinwoo E x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x braum E | 0 / 93 | 0 / 93 | 0 / 0 | 22 / 0 | 0 / 6 |
| jinwoo E x braum E away | 0 / 11 | 0 / 11 | 0 / 0 | 5 / 0 | 0 / 0 |
| jinwoo E away x braum basic | 0 / 65 | 0 / 59 | 0 / 0 | 0 / 0 | 0 / 35 |
| jinwoo E away x braum Q | 0 / 39 | 0 / 61 | 0 / 0 | 0 / 0 | 0 / 60 |
| jinwoo E away x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x braum E | 0 / 60 | 0 / 60 | 0 / 0 | 0 / 0 | 0 / 39 |
| jinwoo E away x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum basic | 100 / 0 | 300 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum Q | 100 / 0 | 300 / 93 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum W | 92 / 0 | 249 / 0 | 7 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum E | 71 / 28 | 215 / 60 | 0 / 0 | 20 / 0 | 28 / 0 |
| jinwoo R x braum E away | 78 / 0 | 236 / 0 | 0 / 0 | 0 / 0 | 21 / 0 |
| jinwoo basic x kite basic | 100 / 0 | 100 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x kite Q | 0 / 100 | 100 / 145 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x kite W | 62 / 0 | 62 / 0 | 37 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x kite E | 100 / 0 | 100 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x kite E away | 86 / 0 | 86 / 0 | 0 / 0 | 0 / 0 | 13 / 0 |
| jinwoo basic x kite R | 0 / 100 | 80 / 310 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x kite basic | 75 / 25 | 260 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x kite Q | 60 / 40 | 208 / 145 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x kite W | 96 / 0 | 315 / 0 | 33 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x kite E | 73 / 0 | 158 / 0 | 0 / 0 | 0 / 0 | 12 / 0 |
| jinwoo Q x kite E away | 55 / 0 | 117 / 0 | 0 / 0 | 0 / 0 | 44 / 0 |
| jinwoo Q x kite R | 40 / 60 | 208 / 310 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x kite basic | 0 / 76 | 0 / 58 | 0 / 23 | 0 / 0 | 0 / 0 |
| jinwoo W x kite Q | 0 / 80 | 0 / 116 | 0 / 20 | 0 / 0 | 0 / 0 |
| jinwoo W x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x kite R | 0 / 88 | 0 / 275 | 0 / 11 | 0 / 0 | 0 / 0 |
| jinwoo E x kite basic | 0 / 100 | 0 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x kite Q | 0 / 90 | 0 / 131 | 0 / 0 | 0 / 0 | 0 / 9 |
| jinwoo E x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x kite R | 0 / 75 | 0 / 233 | 0 / 0 | 0 / 0 | 0 / 24 |
| jinwoo E away x kite basic | 0 / 100 | 0 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x kite Q | 0 / 77 | 0 / 112 | 0 / 0 | 0 / 0 | 0 / 22 |
| jinwoo E away x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x kite R | 0 / 76 | 0 / 236 | 0 / 0 | 0 / 0 | 0 / 23 |
| jinwoo R x kite basic | 100 / 0 | 300 / 60 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x kite Q | 100 / 0 | 300 / 120 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x kite W | 90 / 0 | 270 / 0 | 9 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x kite E | 79 / 0 | 237 / 0 | 0 / 0 | 0 / 0 | 20 / 0 |
| jinwoo R x kite E away | 78 / 0 | 234 / 0 | 0 / 0 | 0 / 0 | 21 / 0 |
| jinwoo R x kite R | 0 / 100 | 300 / 310 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum basic | 0 / 0 | 92 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum Q | 0 / 100 | 92 / 155 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum W | 86 / 0 | 60 / 0 | 13 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum E | 0 / 100 | 92 / 100 | 0 / 0 | 31 / 0 | 0 / 0 |
| braum basic x braum E away | 85 / 0 | 78 / 0 | 0 / 0 | 0 / 0 | 14 / 0 |
| braum Q x braum Q | 0 / 0 | 155 / 155 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x braum W | 86 / 0 | 105 / 0 | 13 / 0 | 0 / 0 | 0 / 0 |
| braum Q x braum E | 53 / 46 | 83 / 100 | 0 / 0 | 14 / 0 | 28 / 0 |
| braum Q x braum E away | 28 / 0 | 44 / 0 | 0 / 0 | 0 / 0 | 71 / 0 |
| braum W x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x braum E | 0 / 90 | 0 / 76 | 0 / 10 | 38 / 0 | 0 / 0 |
| braum W x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E x braum E | 22 / 22 | 77 / 77 | 0 / 0 | 5 / 5 | 22 / 22 |
| braum E x braum E away | 60 / 0 | 60 / 0 | 0 / 0 | 0 / 5 | 39 / 0 |
| braum E away x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite basic | 100 / 0 | 92 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite Q | 0 / 100 | 92 / 145 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite W | 68 / 0 | 62 / 0 | 31 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite E | 100 / 0 | 92 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x kite E away | 76 / 0 | 70 / 0 | 0 / 0 | 0 / 0 | 23 / 0 |
| braum basic x kite R | 0 / 100 | 73 / 310 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x kite basic | 75 / 25 | 116 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x kite Q | 60 / 40 | 93 / 145 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x kite W | 71 / 0 | 110 / 0 | 28 / 0 | 0 / 0 | 0 / 0 |
| braum Q x kite E | 67 / 0 | 105 / 0 | 0 / 0 | 0 / 0 | 18 / 0 |
| braum Q x kite E away | 32 / 0 | 49 / 0 | 0 / 0 | 0 / 0 | 67 / 0 |
| braum Q x kite R | 0 / 100 | 93 / 310 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x kite basic | 0 / 88 | 0 / 53 | 0 / 12 | 0 / 0 | 0 / 0 |
| braum W x kite Q | 0 / 88 | 0 / 106 | 0 / 11 | 0 / 0 | 0 / 0 |
| braum W x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x kite R | 0 / 92 | 0 / 252 | 0 / 7 | 0 / 0 | 0 / 0 |
| braum E x kite basic | 75 / 25 | 75 / 76 | 0 / 0 | 0 / 9 | 0 / 0 |
| braum E x kite Q | 23 / 76 | 75 / 110 | 0 / 0 | 0 / 8 | 0 / 23 |
| braum E x kite W | 83 / 0 | 83 / 0 | 16 / 0 | 0 / 0 | 0 / 0 |
| braum E x kite E | 94 / 0 | 94 / 0 | 0 / 0 | 0 / 21 | 5 / 0 |
| braum E x kite E away | 64 / 0 | 64 / 0 | 0 / 0 | 0 / 0 | 35 / 0 |
| braum E x kite R | 27 / 72 | 60 / 225 | 0 / 0 | 0 / 19 | 0 / 27 |
| braum E away x kite basic | 0 / 100 | 0 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x kite Q | 0 / 78 | 0 / 113 | 0 / 0 | 0 / 0 | 0 / 21 |
| braum E away x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x kite E | 8 / 0 | 8 / 0 | 0 / 0 | 0 / 3 | 0 / 0 |
| braum E away x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E away x kite R | 0 / 77 | 0 / 239 | 0 / 0 | 0 / 0 | 0 / 22 |
| kite basic x kite basic | 0 / 0 | 76 / 76 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite Q | 0 / 100 | 76 / 145 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite W | 76 / 0 | 58 / 0 | 23 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite E | 100 / 0 | 76 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite E away | 100 / 0 | 76 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite basic x kite R | 0 / 100 | 57 / 310 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x kite Q | 0 / 0 | 145 / 145 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite Q x kite W | 80 / 0 | 116 / 0 | 20 / 0 | 0 / 0 | 0 / 0 |
| kite Q x kite E | 94 / 0 | 137 / 0 | 0 / 0 | 0 / 0 | 5 / 0 |
| kite Q x kite E away | 77 / 0 | 112 / 0 | 0 / 0 | 0 / 0 | 22 / 0 |
| kite Q x kite R | 0 / 100 | 120 / 310 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x kite W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite W x kite R | 0 / 88 | 0 / 275 | 0 / 11 | 0 / 0 | 0 / 0 |
| kite E x kite E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E x kite R | 0 / 84 | 0 / 263 | 0 / 0 | 0 / 0 | 0 / 15 |
| kite E away x kite E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| kite E away x kite R | 0 / 76 | 0 / 237 | 0 / 0 | 0 / 0 | 0 / 23 |
| kite R x kite R | 0 / 0 | 310 / 310 | 0 / 0 | 0 / 0 | 0 / 0 |

<!-- end of played -->
