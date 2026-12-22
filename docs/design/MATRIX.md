# Every ability against every ability

Michael's idea (`docs/VISION.md`, point 3): play how every ability meets every other one, so that we know where it breaks, where it
feels janky, and what the animation has to do. This page is written by `relay-tools matrix` between the two marks. The rest is by hand.

## In ten lines

1. **Nothing is broken in the engine.** In all of these matches no dead hero struck, nobody got stuck, nothing happened without a cause, and the seat never decided.
2. **Bug: Phantom Step does not pass anyone.** It pushes him up to 2.25 m ahead, without a hit, and Jinwoo comes only half as far.
3. **Shoulder up close is a stun out of nowhere:** it hits on the tick of the press. No animation can show that.
4. **Shoulder's stun is worth nothing up close:** Braum is 1 tick ahead. From the end of his dash it is 9, and only then a Sweep lands for sure.
5. **Braum's perfect block punishes Braum:** he is held up to 29 ticks longer, and Jinwoo lands more than was blocked.
6. **A button pressed just before a stun ends is lost.** Just before a recovery ends it is kept.
7. **The slide of Dragon Kick pushes too,** up to 1 m.
8. **Hundred Fists can be punished even when all of it hits.** Jinwoo is 8 ticks behind, and Sweep takes 6.
9. **Only Braum's basic, the cross and the dragon can be blocked by looking.** Jinwoo's punch, Sweep and Shoulder come faster than anyone reacts.
10. **Hundred Fists wins almost every stand-up exchange.** So it has to be a skill to stay in it, or to walk out.

## How to use it

| Command (`dotnet run -c Release --project Tools/Relay.Tools -- ...`) | What it does |
|---|---|
| `matrix` | Plays everything and writes the tables below. Fails when a flag has no verdict, or a verdict has no flag any more |
| `matrix check` | Plays everything too, and fails when a pair is not as in `Tools/Relay.Tools/Matrix/known.txt`, when a flag has no verdict or a verdict no flag, or when someone has typed a number into the tables. The tests do the same on every check |
| `matrix accept` | The change was wanted: stores the new fingerprints and writes the tables |
| `matrix show "jinwoo E x braum W" 1000 0` | One meeting, tick by tick: distance in millimetres, and how many ticks later the second one presses |

A new hero or tree joins with one line in `Roster.cs`. Nothing else knows any hero: distances, offsets and buttons follow from his numbers.

**What is played.** Every pair of buttons, at every single tick between "the second is just done when the first presses" and the other way round.
At each of these: both stand at every distance that matters to one of them (touching, in reach of both basics, the end of each reach). Near and at the end of
the reach also: placed at 37 degrees, each one aiming beside on the very edge of every angle his button has
and one degree past it (45 degrees for shots and dashes), five ways of walking, both at 35% HP, both at 1 HP. All of it twice, with
the seats swapped. It is the real tick loop, and everything goes in as commands.

**Size.** 66 pairs are about 172,000 short matches: 15 seconds on our two cores. The check plays all of them. Six heroes without trees make about
ten times as many. By then the check should play only the pairs of heroes whose files changed, and all of them once a night.

**What it does not see.** Walls, brush, other heroes, minions and camps. More than one button each, so no combos, no second charge, nothing kept in
the buffer behind another cast. Ranks and shields. Cooldowns after the meeting, and an open guard that takes nothing. Of the angles only straight, the two edges and
what walking brings. The network: `relay-tools duel` measures that. "Lands for sure" looks at time only, not at reach.

**With more heroes.** Six heroes as they are would give about 400 pairs with a flag. Nobody can judge those one by one, and nobody has to: almost every
flag comes from one button, whoever stands on the other side (Shoulder gave 40 of 77). So a verdict names the button that causes it and a
star, `* x braum E`. Before hero four the command should print what is open grouped by flag and causing button, one line for each group.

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
as it is. A star stands for every button. The first column and the pair are read by the command, so keep them as they are.

| Flag | Pair | Verdict | Why | What the animation has to show |
|---|---|---|---|---|
| OneTickDecides | jinwoo basic x jinwoo W | accepted | The foe circles and is at the edge of reach just when his guard closes. Two edges meet, nothing is wrong. | Fist on tick 6. The guard arc is drawn on exactly the ticks 0 to 5 and is gone on 6. |
| OneTickDecides | jinwoo basic x jinwoo R | accepted | A dragon that flies 45 degrees past him grazes a foe who walks in for his punch. Edge of a 2.5 m wide shot. | The dragon's body is as wide as what hurts, 2.5 m, from tick 27 on. |
| OneTickDecides | jinwoo Q x jinwoo Q | accepted | Both at 35%: the crosses land together only when both pressed on the same tick, and then both fall. That is fair to both. | Cross on 48 for both. Both fall on 48, neither one first. |
| OneTickDecides | jinwoo Q x jinwoo R | accepted | Cross and dragon land on the same tick, both fall. One tick apart the earlier one wins. A race. | Dragon leaves the heel on 27, cross lands on 48. No hit pause that would hide who was first. |
| OneTickDecides | jinwoo R x jinwoo R | accepted | Two dragons released on the same tick finish both. One tick apart the first one wins, because a dead man does not kick. | Release on 27. The one who dies before it breaks off with no trace of a dragon. |
| OneTickDecides | jinwoo W x braum Q | accepted | The guarding one circles out of Sweep's 3.2 m on that very tick. | Sweep's arc is drawn at its full 3.2 m on tick 6, so that a near miss looks like one. |
| OneTickDecides | jinwoo E x braum Q | accepted | The dash carries him out of Sweep's reach on that very tick. | The dash ribbon ends where he really is on each of the ticks 0 to 6. |
| OneTickDecides | braum Q x braum W | accepted | The sweeping one circles, and reach and guard end on the same tick. | Sweep on 6, shield up on 0 to 5, brace stance from 6 on looks different from the open shield. |
| OneTickDecides | braum E x braum E | accepted | Face to face they hit and stun each other only on the same tick, one tick apart the first one wins. Further apart both hit anyway. | Shields meet on the contact tick: one shared impact, both stagger the same way back. |
| HitWithoutWarning | * x braum E | change | From less than about 2.3 m Shoulder hits after 0 to 2 ticks, from touching on the tick of the press. Half a second of stun out of nowhere, and no guard can answer it. Give it 3 ticks of windup. | Ticks 0 to 2: shoulder drops, shield turns in, feet dig in. Travel only from 3 on. |
| HitWithoutWarning | braum E x * | change | The same, seen from the other side. | The same windup on the ticks 0 to 2. |
| StunLeadsNowhere | * x braum E | change | He is held through tick 13 however early he hits. So he is only 1 tick ahead of a foe he touched and 9 ticks ahead at the end of his dash. Only Sweep follows for sure, and only from about 3.7 m. The best hit of his kit pays least where it looks strongest. Let his recovery count from the contact: 5 ticks after it he is always 9 ahead. | The recoil starts on the contact tick, not on tick 9. The stunned one shows it for 15 ticks, and his last 3 show him coming round. |
| StunLeadsNowhere | braum E x * | change | The same, seen from the other side. | The same: recoil from the contact tick on. |
| StunNotFelt | jinwoo R x braum E | accepted | The dragon left on 27 and he stands in his own recovery until 44. A stun that late takes almost nothing from him. Stun him before 27 and you save yourself: that is the point of a long windup. | 27 is a visible turning point: before it he winds up, after it he is spent. The stun stars still show, or it looks like a bug. |
| SlowNotFelt | jinwoo R x braum Q | accepted | He is held by his own kick for longer than the slow of 36 ticks lasts. Sweep still does its 155. | The slow mark on his feet waits until he may walk, on 45, and is not shown if nothing is left of it. |
| OrderEaten | * x braum E | change | A button pressed in the last 4 ticks of a stun is refused. The same press in the last 4 ticks of his own recovery is kept. For the player both are "I pressed as soon as I could". Keep it through the end of a stun too. | A press that is kept lights up its button at once, and the move starts on the tick after the stun. |
| OrderEaten | braum E x * | change | The same, seen from the other side. | The same. |
| DashEndsInside | jinwoo E x * | bug | Phantom Step does not pass anybody. It runs into the body, both are pushed apart on every tick, and he comes 2.25 m instead of 4.5 m. One degree beside, and he slides past and comes 3.4 m. | The step must go through as a phantom and end on its real place, 4.5 m away, on tick 6. If that place is taken, the end pose is beside the foe, not in him. |
| DashEndsInside | * x jinwoo E | bug | The same. | The same. |
| DashEndsInside | braum E x braum E away | accepted | He runs into someone who dashes off in front of him and catches up only on the last ticks. The contact counts as a hit. | The impact is on the tick of the contact, in the run and not at its end. |
| ShovedWithoutAHit | jinwoo E x * | bug | Whoever stands in the way of a Phantom Step is pushed up to 2.25 m, with no hit, no event and no sound. So Jinwoo can push a foe under a gate or out of the ring. No rule says that he can. | Nothing may move the foe. A gust on his clothes on the tick on which the phantom passes. |
| ShovedWithoutAHit | * x jinwoo E | bug | The same. | The same. |
| ShovedWithoutAHit | * x jinwoo R | change | The slide before the kick pushes a foe who touches him up to 1 m ahead. SPEC section 12 lets him slide only on a clear path. Stop the slide at the body. | Ticks 6 to 23: he rises in front of the foe and turns on the spot, so the heel at 27 comes from a clear distance. |
| ShovedWithoutAHit | jinwoo R x * | change | The same. | The same. |
| BothLost | jinwoo R x jinwoo R | accepted | One aims beside, the other's slide carries him past the line, and both dragons miss. Two ultimates gone, but both saw it for 27 ticks. | The line of the dragon can be read from the hips from tick 6 on, and does not follow the foe. |
| ShotFromTheGrave | jinwoo R x jinwoo R | accepted | SPEC section 38: what is released stays. The dragon was in the air 1 or 2 ticks before he died. | The dragon stays whole and bright after its master falls. It has left the body visibly on 27. |
| BlockCostsMore | jinwoo basic x braum W | change | He takes a punch of 100 on the shield and is held for up to 29 more ticks. Jinwoo is free after 1: three fists or a dragon land for sure, and even braced they do up to 195. Not to press W was better. A perfect block should let him go. | The perfect block rings on the tick of the hit and opens his stance. A plain brace stays closed until 29. The two must look different at once. |
| BlockCostsMore | braum basic x braum W | change | The same: the Sweep after it does 100 through the brace, more than the 92 he blocked. | The same. |

## Played

<!-- played: do not edit, relay-tools matrix writes this -->

66 pairs, 171,853 matches.

### The rules for a flag

| Flag | What the player would say | |
|---|---|---|
| `HitFromTheDead` | A blow of someone who was already dead before this tick. | broken: may never happen |
| `HitOnTheDead` | Something still happens to someone who is dead. | broken: may never happen |
| `EffectWithoutCause` | I am hurt, stunned or stopped, or my own move is gone, and nothing on the screen explains it. Or one blow hits twice. | broken: may never happen |
| `StuckInEachOther` | We stand in each other and do not come apart. | broken: may never happen |
| `SeatDecides` | The same press at the same time has another result only because I sit in the other seat. | broken: may never happen |
| `BothLost` | We both pressed, both would have worked alone, and together neither did anything. | janky: needs a verdict |
| `OneTickDecides` | Exactly one tick (33 ms) gives another result than the tick before and the tick after, and at least one basic of damage or a stun hangs on it. | janky: needs a verdict |
| `HitWithoutWarning` | I am hit less than 100 ms after the press, so there was nothing to see. | janky: needs a verdict |
| `ShotFromTheGrave` | The shot of a dead hero still hits me. | janky: needs a verdict |
| `StunNotFelt` | I stunned him, but he was busy anyway and lost less than 200 ms. | janky: needs a verdict |
| `SlowNotFelt` | I slowed him, but he could not have walked faster anyway and lost less than 200 ms. | janky: needs a verdict |
| `StunLeadsNowhere` | I stunned him, but before I am free and my fastest other hit lands, he can act again. | janky: needs a verdict |
| `DashEndsInside` | A dash wants to end in the other one, and both are thrown apart. | janky: needs a verdict |
| `ShovedWithoutAHit` | I stood still, no hit touched me, and his dash moved me by half a body or more. What moves me after a hit is not counted. | janky: needs a verdict |
| `BlockCostsMore` | I blocked, and while I am still held he hits me for more than I blocked. | janky: needs a verdict |
| `OrderEaten` | I pressed at most 4 ticks too early, and the press is lost instead of kept. | janky: needs a verdict |

### Who comes out ahead

Average damage lead of the row's hero over all offsets and distances, both standing and aiming well. `!` means: something is flagged.

| jinwoo \ jinwoo | basic | Q | W | E | E away | R |
|---|---:|---:|---:|---:|---:|---:|
| **basic** | 0 | -285 | +62 ! | +100 ! | +58 | -220 ! |
| **Q** | +285 | 0 ! | +315 | +344 ! | +124 | -67 ! |
| **W** | -62 ! | -315 | 0 | 0 ! | 0 | -270 ! |
| **E** | -100 ! | -344 ! | 0 ! | 0 ! | 0 ! | -300 ! |
| **E away** | -58 | -124 | 0 | 0 ! | 0 | -234 ! |
| **R** | +220 ! | +67 ! | +270 ! | +300 ! | +234 ! | 0 ! |

| jinwoo \ braum | basic | Q | W | E | E away |
|---|---:|---:|---:|---:|---:|
| **basic** | +8 | -55 | +64 ! | 0 ! | +80 |
| **Q** | +295 | +191 | +290 | +24 ! | +103 |
| **W** | -62 | -110 ! | 0 | -81 ! | 0 |
| **E** | -92 ! | -139 ! | 0 ! | -100 ! | 0 ! |
| **E away** | -49 | -61 | 0 | -65 ! | 0 |
| **R** | +226 ! | +207 ! | +249 ! | +142 ! | +234 ! |

| braum \ braum | basic | Q | W | E | E away |
|---|---:|---:|---:|---:|---:|
| **basic** | 0 | -63 | +60 ! | -8 ! | +68 |
| **Q** | +63 | 0 | +105 ! | -35 ! | +35 |
| **W** | -60 ! | -105 ! | 0 | -74 ! | 0 |
| **E** | +8 ! | +35 ! | +74 ! | 0 ! | +59 ! |
| **E away** | -68 | -35 | 0 | -59 ! | 0 |

### Frame advantage of every hit

Ticks of 33 ms. "Ahead" is how much earlier than the foe the attacker can act again. Several numbers: it depends on the distance, or on when the guard was pressed. For sure: it lands before the other one can press anything, if he is in reach.

| Hit | Lands on | Damage | Ahead on hit | Ahead when jinwoo blocks | Ahead when braum blocks | Then lands for sure | The foe hit by it lands for sure |
|---|---|---:|---:|---:|---:|---|---|
| jinwoo basic | 6 | 100 | 0 | 0 | +24 to +29 | nothing | nothing |
| jinwoo Q #1 | 5 | 55 | -51 | -51 | -27 to -22 | nothing | he goes on hitting |
| jinwoo Q #2 | 14 | 55 | -42 | -42 | -18 to -13 | nothing | he goes on hitting |
| jinwoo Q #3 | 23 | 55 | -33 | -33 | -9 to -4 | nothing | he goes on hitting |
| jinwoo Q #4 | 32 | 55 | -24 | -24 | 0 to +5 | nothing | he goes on hitting |
| jinwoo Q #5 | 48 | 200 | -8 | -8 | +16 to +21 | nothing | jinwoo basic, Q; braum Q, E |
| jinwoo R | 27 to 45 | 300 | -17 to 0 | -17 to 0 | +7 to +29 | nothing | nothing |
| braum basic | 9 | 92 | 0 | 0 | +24 to +29 | nothing | nothing |
| braum Q | 6 | 155 | -5 | -5 | +19 to +24 | nothing | braum E |
| braum E | 0 to 8 | 100 | +1 to +9 | -13 to -5 | +11 to +24 | only from the end of its reach: Q | nothing |

### Can a guard still answer after seeing it?

The last tick on which the guard may be pressed and still take the first hit. From tick 9 on a person can do it by looking (200 ms to react, 80 ms on the way). Before that it is a guess.

| Attack | Guard of | Distance | Last press for the first hit | By looking? | Last press for any hit | Presses in between that block nothing |
|---|---|---:|---:|---|---:|---:|
| jinwoo basic | jinwoo | 1.8 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | jinwoo | 2.0 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | braum | 1.8 m | 6 | no, a guess | 6 | 0 |
| jinwoo basic | braum | 2.0 m | 6 | no, a guess | 6 | 0 |
| jinwoo Q | jinwoo | 1.8 m | 5 | no, a guess | 48 | 19 |
| jinwoo Q | jinwoo | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo Q | braum | 1.8 m | 5 | no, a guess | 48 | 19 |
| jinwoo Q | braum | 3.2 m | 48 | yes | 48 | 0 |
| jinwoo R | jinwoo | 1.8 m | 27 | yes | 27 | 0 |
| jinwoo R | jinwoo | 15.0 m | 45 | yes | 45 | 0 |
| jinwoo R | braum | 1.8 m | 27 | yes | 27 | 0 |
| jinwoo R | braum | 15.0 m | 45 | yes | 45 | 0 |
| braum basic | jinwoo | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | jinwoo | 2.2 m | 9 | yes | 9 | 0 |
| braum basic | braum | 1.8 m | 9 | yes | 9 | 0 |
| braum basic | braum | 2.2 m | 9 | yes | 9 | 0 |
| braum Q | jinwoo | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | jinwoo | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum Q | braum | 1.8 m | 6 | no, a guess | 6 | 0 |
| braum Q | braum | 3.2 m | 6 | no, a guess | 6 | 0 |
| braum E | jinwoo | 1.8 m | 1 | no, a guess | 1 | 0 |
| braum E | jinwoo | 5.0 m | 8 | no, a guess | 8 | 0 |
| braum E | braum | 1.8 m | 1 | no, a guess | 1 | 0 |
| braum E | braum | 5.0 m | 8 | no, a guess | 8 | 0 |

### Every flagged pair

| Pair | Flag | Times | Simplest scene | Verdict |
|---|---|---:|---|---|
| jinwoo basic x jinwoo W | OneTickDecides | 1 | 1.8 m, walking stands / around, both press on tick 0, seen on tick 0: 100 damage | accepted |
| jinwoo basic x jinwoo E | DashEndsInside | 315 | 1.0 m, both press on tick 0, seen on tick 0: 642 mm deep | bug |
| jinwoo basic x jinwoo E | ShovedWithoutAHit | 199 | 1.0 m, both press on tick 0, seen on tick 0: 2250 mm | bug |
| jinwoo basic x jinwoo R | OneTickDecides | 1 | 7.5 m, the second aims 45 degrees beside, the second presses 1 later, seen on tick 1: 300 damage | accepted |
| jinwoo basic x jinwoo R | ShovedWithoutAHit | 405 | 1.0 m, both press on tick 0, seen on tick 0: 1000 mm | change |
| jinwoo Q x jinwoo Q | OneTickDecides | 1 | 1.8 m, both at 35% HP, both press on tick 0, seen on tick 0: 200 damage | accepted |
| jinwoo Q x jinwoo E | DashEndsInside | 1138 | 1.0 m, both press on tick 0, seen on tick 0: 642 mm deep | bug |
| jinwoo Q x jinwoo E | ShovedWithoutAHit | 884 | 1.0 m, both press on tick 0, seen on tick 0: 2250 mm | bug |
| jinwoo Q x jinwoo R | OneTickDecides | 1 | 1.8 m, both at 35% HP, the second presses 21 later, seen on tick 21: 200 damage | accepted |
| jinwoo Q x jinwoo R | ShovedWithoutAHit | 733 | 1.0 m, both press on tick 0, seen on tick 0: 1000 mm | change |
| jinwoo W x jinwoo E | DashEndsInside | 320 | 1.0 m, both press on tick 0, seen on tick 0: 642 mm deep | bug |
| jinwoo W x jinwoo E | ShovedWithoutAHit | 233 | 1.0 m, both press on tick 0, seen on tick 0: 2250 mm | bug |
| jinwoo W x jinwoo R | ShovedWithoutAHit | 485 | 1.0 m, both press on tick 0, seen on tick 0: 1000 mm | change |
| jinwoo E x jinwoo E | DashEndsInside | 200 | 4.5 m, the first presses 5 later, seen on tick 0: 642 mm deep | bug |
| jinwoo E x jinwoo E | ShovedWithoutAHit | 162 | 1.0 m, the first presses 2 later, seen on tick 0: 643 mm | bug |
| jinwoo E x jinwoo E away | DashEndsInside | 116 | 1.0 m, both press on tick 0, seen on tick 0: 643 mm deep | bug |
| jinwoo E x jinwoo E away | ShovedWithoutAHit | 55 | 1.0 m, the second presses 2 later, seen on tick 0: 643 mm | bug |
| jinwoo E x jinwoo R | DashEndsInside | 653 | 1.0 m, both press on tick 0, seen on tick 0: 642 mm deep | bug |
| jinwoo E x jinwoo R | ShovedWithoutAHit | 619 | 1.0 m, both press on tick 0, seen on tick 0: 944 mm | bug |
| jinwoo E away x jinwoo R | ShovedWithoutAHit | 225 | 1.0 m, the first presses 15 later, seen on tick 0: 500 mm | change |
| jinwoo R x jinwoo R | BothLost | 26 | 1.8 m, the first aims 45 degrees beside, both press on tick 0, seen on tick 0 | accepted |
| jinwoo R x jinwoo R | OneTickDecides | 1 | 1.8 m, both at 35% HP, both press on tick 0, seen on tick 0: 420 damage | accepted |
| jinwoo R x jinwoo R | ShotFromTheGrave | 12 | 7.5 m, both at 35% HP, the first presses 1 later, seen on tick 30: 1 ticks after the death | accepted |
| jinwoo R x jinwoo R | ShovedWithoutAHit | 868 | 1.0 m, the first presses 9 later, seen on tick 0: 500 mm | change |
| jinwoo basic x braum W | BlockCostsMore | 113 | 1.0 m, the second presses 1 later, seen on tick 6: 105 damage taken | change |
| jinwoo basic x braum E | HitWithoutWarning | 368 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| jinwoo basic x braum E | StunLeadsNowhere | 379 | 1.0 m, both press on tick 0, seen on tick 0: 1 ticks ahead of him | change |
| jinwoo Q x braum E | HitWithoutWarning | 811 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| jinwoo Q x braum E | StunLeadsNowhere | 898 | 1.0 m, both press on tick 0, seen on tick 0: 1 ticks ahead of him | change |
| jinwoo Q x braum E | OrderEaten | 80 | 1.0 m, the first presses 11 later, seen on tick 11: 4 ticks too early | change |
| jinwoo W x braum Q | OneTickDecides | 1 | 3.2 m, walking stands / around, both press on tick 0, seen on tick 0: 155 damage | accepted |
| jinwoo W x braum E | HitWithoutWarning | 395 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| jinwoo W x braum E | StunLeadsNowhere | 310 | 1.0 m, the first presses 1 later, seen on tick 0: 1 ticks ahead of him | change |
| jinwoo W x braum E | OrderEaten | 76 | 1.0 m, the first presses 11 later, seen on tick 11: 4 ticks too early | change |
| jinwoo E x braum basic | DashEndsInside | 375 | 1.0 m, both press on tick 0, seen on tick 0: 642 mm deep | bug |
| jinwoo E x braum basic | ShovedWithoutAHit | 235 | 1.0 m, both press on tick 0, seen on tick 0: 2250 mm | bug |
| jinwoo E x braum Q | OneTickDecides | 1 | 4.5 m, the first aims 45 degrees beside, the first presses 2 later, seen on tick 2: 155 damage | accepted |
| jinwoo E x braum Q | DashEndsInside | 475 | 1.0 m, both press on tick 0, seen on tick 0: 642 mm deep | bug |
| jinwoo E x braum Q | ShovedWithoutAHit | 324 | 1.0 m, both press on tick 0, seen on tick 0: 2250 mm | bug |
| jinwoo E x braum W | DashEndsInside | 816 | 1.0 m, both press on tick 0, seen on tick 0: 642 mm deep | bug |
| jinwoo E x braum W | ShovedWithoutAHit | 560 | 1.0 m, both press on tick 0, seen on tick 0: 2250 mm | bug |
| jinwoo E x braum E | HitWithoutWarning | 451 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| jinwoo E x braum E | StunLeadsNowhere | 465 | 1.0 m, both press on tick 0, seen on tick 0: 1 ticks ahead of him | change |
| jinwoo E x braum E | DashEndsInside | 227 | 1.0 m, the second presses 6 later, seen on tick 0: 642 mm deep | bug |
| jinwoo E x braum E | ShovedWithoutAHit | 166 | 1.0 m, the second presses 1 later, seen on tick 0: 643 mm | bug |
| jinwoo E x braum E | OrderEaten | 72 | 1.0 m, the first presses 11 later, seen on tick 11: 4 ticks too early | change |
| jinwoo E x braum E away | DashEndsInside | 202 | 1.0 m, both press on tick 0, seen on tick 0: 642 mm deep | bug |
| jinwoo E x braum E away | ShovedWithoutAHit | 55 | 1.0 m, the second presses 2 later, seen on tick 0: 643 mm | bug |
| jinwoo E away x braum E | HitWithoutWarning | 265 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| jinwoo E away x braum E | StunLeadsNowhere | 241 | 1.0 m, both press on tick 0, seen on tick 0: 1 ticks ahead of him | change |
| jinwoo E away x braum E | OrderEaten | 68 | 1.0 m, the first presses 11 later, seen on tick 11: 4 ticks too early | change |
| jinwoo R x braum basic | ShovedWithoutAHit | 358 | 1.0 m, both press on tick 0, seen on tick 0: 1000 mm | change |
| jinwoo R x braum Q | SlowNotFelt | 180 | 1.0 m, both press on tick 0, seen on tick 6: 0 ticks slowed | accepted |
| jinwoo R x braum Q | ShovedWithoutAHit | 497 | 1.0 m, both press on tick 0, seen on tick 0: 1000 mm | change |
| jinwoo R x braum W | ShovedWithoutAHit | 653 | 1.0 m, both press on tick 0, seen on tick 0: 1000 mm | change |
| jinwoo R x braum E | HitWithoutWarning | 864 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| jinwoo R x braum E | StunNotFelt | 121 | 5.0 m, the second presses 23 later, seen on tick 27: 0 ticks lost | accepted |
| jinwoo R x braum E | StunLeadsNowhere | 891 | 1.0 m, both press on tick 0, seen on tick 0: 1 ticks ahead of him | change |
| jinwoo R x braum E | ShovedWithoutAHit | 283 | 1.0 m, the second presses 14 later, seen on tick 0: 500 mm | change |
| jinwoo R x braum E | OrderEaten | 44 | 1.0 m, the first presses 11 later, seen on tick 11: 4 ticks too early | change |
| jinwoo R x braum E away | ShovedWithoutAHit | 225 | 1.0 m, the second presses 15 later, seen on tick 0: 500 mm | change |
| braum basic x braum W | BlockCostsMore | 105 | 1.0 m, the second presses 4 later, seen on tick 9: 100 damage taken | change |
| braum basic x braum E | HitWithoutWarning | 398 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| braum basic x braum E | StunLeadsNowhere | 421 | 1.0 m, both press on tick 0, seen on tick 0: 1 ticks ahead of him | change |
| braum Q x braum W | OneTickDecides | 1 | 3.2 m, walking around / stands, both press on tick 0, seen on tick 0: 100 damage | accepted |
| braum Q x braum E | HitWithoutWarning | 443 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| braum Q x braum E | StunLeadsNowhere | 474 | 1.0 m, both press on tick 0, seen on tick 0: 1 ticks ahead of him | change |
| braum Q x braum E | OrderEaten | 80 | 1.0 m, the first presses 11 later, seen on tick 11: 4 ticks too early | change |
| braum W x braum E | HitWithoutWarning | 633 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| braum W x braum E | StunLeadsNowhere | 577 | 1.0 m, the first presses 1 later, seen on tick 0: 1 ticks ahead of him | change |
| braum W x braum E | OrderEaten | 76 | 1.0 m, the first presses 11 later, seen on tick 11: 4 ticks too early | change |
| braum E x braum E | OneTickDecides | 1 | 1.0 m, both press on tick 0, seen on tick 0: 100 damage | accepted |
| braum E x braum E | HitWithoutWarning | 938 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| braum E x braum E | StunLeadsNowhere | 842 | 1.0 m, the first presses 1 later, seen on tick 0: 1 ticks ahead of him | change |
| braum E x braum E | OrderEaten | 136 | 1.0 m, the first presses 11 later, seen on tick 11: 4 ticks too early | change |
| braum E x braum E away | HitWithoutWarning | 262 | 1.0 m, both press on tick 0, seen on tick 0: 0 ticks of warning | change |
| braum E x braum E away | StunLeadsNowhere | 254 | 1.0 m, both press on tick 0, seen on tick 0: 1 ticks ahead of him | change |
| braum E x braum E away | DashEndsInside | 5 | 2.0 m, the second presses 2 later, seen on tick 0: 334 mm deep | accepted |
| braum E x braum E away | OrderEaten | 68 | 1.0 m, the second presses 11 later, seen on tick 11: 4 ticks too early | change |

### Every pair

Shares of all plain meetings, first / second. Blocked, stopped and wasted count what happened to that one's own button. Wasted: it hits when nobody answers, and here it hit nothing.

| Pair | Ahead % | Damage | Blocked % | Stopped % | Wasted % |
|---|---:|---:|---:|---:|---:|
| jinwoo basic x jinwoo basic | 0 / 0 | 100 / 100 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo Q | 0 / 100 | 100 / 385 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo W | 62 / 0 | 62 / 0 | 37 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo E | 100 / 0 | 100 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x jinwoo E away | 58 / 0 | 58 / 0 | 0 / 0 | 0 / 0 | 41 / 0 |
| jinwoo basic x jinwoo R | 0 / 100 | 80 / 300 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo Q | 0 / 0 | 346 / 346 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo W | 96 / 0 | 315 / 0 | 33 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo E | 95 / 0 | 344 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x jinwoo E away | 59 / 0 | 124 / 0 | 0 / 0 | 0 / 0 | 40 / 0 |
| jinwoo Q x jinwoo R | 52 / 47 | 232 / 300 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x jinwoo R | 0 / 90 | 0 / 270 | 0 / 9 | 0 / 0 | 0 / 0 |
| jinwoo E x jinwoo E | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x jinwoo E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x jinwoo R | 0 / 100 | 0 / 300 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x jinwoo E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x jinwoo R | 0 / 78 | 0 / 234 | 0 / 0 | 0 / 0 | 0 / 21 |
| jinwoo R x jinwoo R | 0 / 0 | 300 / 300 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum basic | 100 / 0 | 100 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum Q | 0 / 100 | 100 / 155 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum W | 85 / 0 | 64 / 0 | 15 / 0 | 0 / 0 | 0 / 0 |
| jinwoo basic x braum E | 0 / 0 | 100 / 100 | 0 / 0 | 25 / 0 | 0 / 0 |
| jinwoo basic x braum E away | 80 / 0 | 80 / 0 | 0 / 0 | 0 / 0 | 19 / 0 |
| jinwoo Q x braum basic | 100 / 0 | 387 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x braum Q | 100 / 0 | 346 / 155 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x braum W | 97 / 0 | 290 / 0 | 24 / 0 | 0 / 0 | 0 / 0 |
| jinwoo Q x braum E | 42 / 57 | 124 / 100 | 0 / 0 | 57 / 0 | 23 / 0 |
| jinwoo Q x braum E away | 48 / 0 | 103 / 0 | 0 / 0 | 0 / 0 | 51 / 0 |
| jinwoo W x braum basic | 0 / 68 | 0 / 62 | 0 / 31 | 0 / 0 | 0 / 0 |
| jinwoo W x braum Q | 0 / 71 | 0 / 110 | 0 / 28 | 0 / 0 | 0 / 0 |
| jinwoo W x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo W x braum E | 0 / 81 | 0 / 81 | 0 / 18 | 0 / 0 | 0 / 0 |
| jinwoo W x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x braum basic | 0 / 100 | 0 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x braum Q | 0 / 89 | 0 / 139 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E x braum E | 0 / 100 | 0 / 100 | 0 / 0 | 29 / 0 | 0 / 0 |
| jinwoo E x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x braum basic | 0 / 53 | 0 / 49 | 0 / 0 | 0 / 0 | 0 / 46 |
| jinwoo E away x braum Q | 0 / 39 | 0 / 61 | 0 / 0 | 0 / 0 | 0 / 60 |
| jinwoo E away x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo E away x braum E | 0 / 65 | 0 / 65 | 0 / 0 | 0 / 0 | 0 / 34 |
| jinwoo E away x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum basic | 100 / 0 | 300 / 73 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum Q | 100 / 0 | 300 / 93 | 0 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum W | 92 / 0 | 249 / 0 | 7 / 0 | 0 / 0 | 0 / 0 |
| jinwoo R x braum E | 67 / 32 | 202 / 60 | 0 / 0 | 21 / 0 | 32 / 0 |
| jinwoo R x braum E away | 78 / 0 | 234 / 0 | 0 / 0 | 0 / 0 | 21 / 0 |
| braum basic x braum basic | 0 / 0 | 92 / 92 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum Q | 0 / 100 | 92 / 155 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum W | 86 / 0 | 60 / 0 | 13 / 0 | 0 / 0 | 0 / 0 |
| braum basic x braum E | 0 / 100 | 92 / 100 | 0 / 0 | 31 / 0 | 0 / 0 |
| braum basic x braum E away | 74 / 0 | 68 / 0 | 0 / 0 | 0 / 0 | 25 / 0 |
| braum Q x braum Q | 0 / 0 | 155 / 155 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum Q x braum W | 86 / 0 | 105 / 0 | 13 / 0 | 0 / 0 | 0 / 0 |
| braum Q x braum E | 41 / 58 | 64 / 100 | 0 / 0 | 15 / 0 | 38 / 0 |
| braum Q x braum E away | 23 / 0 | 35 / 0 | 0 / 0 | 0 / 0 | 76 / 0 |
| braum W x braum W | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum W x braum E | 0 / 89 | 0 / 74 | 0 / 10 | 40 / 0 | 0 / 0 |
| braum W x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| braum E x braum E | 27 / 27 | 72 / 72 | 0 / 0 | 13 / 13 | 27 / 27 |
| braum E x braum E away | 59 / 0 | 59 / 0 | 0 / 0 | 0 / 0 | 40 / 0 |
| braum E away x braum E away | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |

<!-- end of played -->
