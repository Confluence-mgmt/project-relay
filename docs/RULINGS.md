# Rulings

Where `SPEC.md` was unclear, disagreed with itself, or was changed by Michael. These win over the spec.
"Default" means the orchestrator chose it, told Michael, and he can still change it.

| # | Spec | Ruling | From |
|---|---|---|---|
| R1 | 13, 20, 34 | The match server is a plain .NET 10 program for Linux x64, not a Unity Dedicated Server player. See decision 0001 | Michael, 22 Dec 2026 |
| R2 | 34 | Unity work runs on Michael's PC with a Personal licence. Editor pinned to 6000.3.31f1 unless the first clean build forces a change | Michael chose the PC, 22 Dec 2026. The exact version is a default |
| R3 | 29 | The repo is public for now. Michael makes it private later | Michael, 22 Dec 2026 |
| R4 | 02, 41 X02 | `visual` blocks the duel, but X02 checks every shipping asset, which cannot be true that early. X02 runs on each asset as it arrives and once in full at V1. The Phase 2 duel may use placeholder art. Michael's approval of the lane sample (section 17) still comes before roster art | Default |
| R5 | 07 | "Stop new spawns after 11:30" means boss spawns. Lane waves run until 15:00. Otherwise the last boss could not pay its ram | Default |
| R6 | 10 | The boss's "additional armored ram" uses normal siege ram stats. Section 05 says there is no armor. "Armored" is a look | Default |
| R7 | 35 | Bought asset sources never enter this repo while it is public. Only free assets whose terms allow it do, each with an intake record | Default, follows section 35 |
| R8 | 15, 16 | A confirmed enemy branch is shown in Tab and by icon, as in 15. "Hidden path" in 16 means movement, not the skill branch | Default |
| R9 | 05 | Speeds do not divide evenly into ticks (5.5 m/s is 183.33 mm per tick). Movement carries the remainder in thirtieths of a millimetre, so 30 straight ticks cover exactly one second of distance | Default |
| R10 | 06 | The base disc (centre x -62, radius 11) reaches past the map edge at x -72. The map edge wins | Default |
| R11 | 06, 38 | The core (radius 3) overlaps the fountain disc (radius 4) by 1 m. The core still blocks walking. The fountain still heals and damages in its whole disc | Default |
| R12 | 41 X01 | "Build both targets" means the Unity Windows client and the .NET Linux server package | Follows R1 |
| R13 | 06 | Only the four listed sight walls (and later, temporary walls) block sight. Forest blocks walking and shots, not sight, because section 06 lists sight walls separately. Judge it again in the first real match: if the jungle feels too open, forest blocks sight too | Default |
| R14 | 06 | Changed by R114. "Attacking from brush reveals" counts from the start of the windup, for basics and abilities. Walls still block a revealed hero, because the reveal only undoes brush | Default |
| R15 | 06 | Equal routes: west settles ties north then clockwise, east north then counter-clockwise, so both teams walk exactly mirrored routes. With one rule for both, one team walked up to 4.4 m further | Default, from the locked symmetry of the map |
| R16 | 04, 38 | Q, E and R are refused while a basic is winding up. Only W cancels it. The input buffer holds casts only, and any newer order clears it | Default |
| R17 | 12 | Phantom Step gives control back after its 7 dash ticks. The standard 5-tick recovery would contradict the 9 ticks between casts | Default |
| R18 | 05, 12 | Only the centre line of a shot stops at walls. Heroes are hit by its full width. Otherwise the 2.5 m dragon would catch on 5 m paths | Default |
| R19 | 05 | A push happens in full on the tick of the hit. A root or push stops a dash, and the rest of the cast goes on | Default |
| R20 | 04, 12 | For a second Phantom Step, the 9 ticks between casts count as recovery. An E pressed in the last four of them is kept and starts on tick 9. Otherwise a slightly early second dash would always be refused. While a cast is kept, no new basic starts, or a standing attack order would swallow it | Default |
| R21 | 05, 12 | A root stops a cast's own movement (E's dash, R's slide) only if the hero is rooted on a tick when that movement would happen. It then stops the rest of that movement. A root that has ended before the slide begins changes nothing, because a root too short to matter should not cancel a slide that starts later | Default |
| R22 | 08 | Without a takedown nobody gets assist gold. If the environment kills a hero who was only slowed or stunned, nobody is paid | Default |
| R23 | 08 | "Environment" means everything that is not an enemy hero: minions, structures, camps, the boss and the fountain. The takedown then goes to the last enemy hero who did damage within 8 s. If two did so on the same tick, the later one in hit order gets it | Default |
| R24 | 07 | 15:00 is tick 27,000. Structures take no more damage from that tick on, also not from shots already flying. Ring time counts from the same tick, and a capture must be complete by tick 28,799 | Default |
| R25 | 08 | The rank bonus does not count against gates or cores | Default |
| R26 | 10, 32 | A Smith claim that completes on a tick beats damage, a push or death on that same tick. Expiry on that tick still wins | Default |
| R27 | 10 | A claim starts with a fresh press of F while the Smith kneels. Holding F through the kneel does not count, or both teams would often start on one tick. A lane ping counts from the start of the claim up to the tick before it completes | Default |
| R28 | 10 | The Smith's return leaves from the place of the block, 14 ticks later, even if that hero has moved or died. If the pit empties after a windup has begun, the last line stays and the strike still leaves | Default |
| R29 | 13, 15 | A pick read on the deadline tick is too late. Only an ability cast delays a chosen skill, not the windup of a basic attack. When a cooldown changes, only the running charge is scaled, and later ones use the new time | Default |
| R30 | 32 | Test bots. "Safe" to last-hit: within 8 m of the minion the enemy heroes do not outnumber the own ones, and no enemy gate or core reaches it unless an own minion stands in that reach too. "Threatened lane": a seen enemy hero or minion within 14 m of a standing own gate or core | Default |
| R31 | 32 | Test bots. A retreat below 30% HP lasts until HP is full. A jungle bot helps a lane for at most 15 s a round, and fights a rival in the pit before it claims | Default |
| R32 | 23 | A replay names its map and does not contain it. Any change to ground, walls or brush needs a new rules version. A test pins the map's checksum as a reminder | Default |
| R33 | 12 | Jinwoo walks freely while Q runs, at his normal speed, and his standing order goes on. The direction of the punches stays locked at the press. No basic, W, E or R starts until Q ends. All numbers are to be tuned later | Michael, 22 Dec 2026 |
| R34 | 11, 32 | Ranged basics. A shot leaves at release even if the target is out of reach by then, only blows check again. It follows for 60 ticks. Sight is judged after movement on every tick, and a shot that loses its target is a miss that costs the attack | Default |
| R35 | 11, 32 | A dead shooter still sees for his flying shot from where he fell. No other dead hero does. Snapshots must never show such a shot in a way that gives a hidden target away | Default |
| R36 | 12, 32 | A guard judges a following shot by where the shot was when the tick began | Default |
| R37 | 38 | A move of more than 2 m in one tick is a teleport and is not hit on the way, also by straight shots. The first hero with a real teleport or Vex's Shade must mark it, not guess from the distance | Default |
| R38 | 04 | Replaces the end of R16: a move or attack order keeps the cast waiting in the buffer. Only another cast replaces it, and only stop, hold, stun or death clears it. Players click all the time while Q runs, and a click must not eat a skill | Default |
| R39 | 06, 32 | Changed by R114. Adds to R14: every hit of a cast and every shot that leaves reveals too, from where the hero stands on that tick, not only the start of the cast. Otherwise Jinwoo could walk into brush and punch unseen | Default |
| R40 | 17, 35 | The look is A, "Painted Rift" (`docs/assets/LOOKS.md`): Z! MOBA map, Raiga as Jinwoo, N-hance heroes and creatures. Michael liked all six hero picks, the dragon and the forest creatures, and wants many kinds of creatures: bear, boar, ogres, trolls | Michael, 22 December |
| R41 | 08, 09 | If heroes of both teams hit a dying camp at the same moment, both killed it and share: 40 gold and 6% HP each. Otherwise the order of the cast ids would always favour the west. For minions, structures and heroes all enemies are one team, so no side has an edge there | Default |
| R42 | 12 | Blocking the hit of a minion or a camp uses up the guard, gives no bonus, and leaves an older bonus alone. Only blocks of enemy heroes are rewarded, and of the Smith once he exists | Default |
| R43 | 09 | A camp on its way home cannot be targeted. An attack order on it ends | Default |
| R44 | 12, 38 | Dragon Kick passes through minions and camps and hurts heroes only. Hundred Fists hits minions and camps, never structures | Default |
| R45 | 32, 38 | The walls of a gate or core stop neither its own shots nor shots aimed at it | Default |
| R46 | 11, 32 | The shot of a dead minion needs someone else of its team to see the target. R35 is for heroes only | Default |
| R47 | 09 | A camp has the standard body of 0.5 m radius | Default |
| R48 | 35 | Only the map is worth paying for now. Characters come from free sources or we make them. No letters to makers. Files from the Unity Store are imported by Michael, and agents never open them, because the licence forbids it without the maker's consent (R41 to R47 come with T-050) | Michael, 22 December |
| R49 | 17, 18, 36 | Every character is judged inside the look of the map he will stand in, at game size and close up, never alone on a gray floor. He must match the richness of Z! MOBA. Stand-in bodies are never shown as progress on looks | Michael, 22 December |
| R50 | 32 | Minions walk on their own road and in both bases, nowhere else. A push cannot move them out either | Default |
| R51 | 32 | Hurting a hero calls his minions and gates for help even if that hit kills him. Those that died on that tick do not help | Default |
| R52 | 07, 32 | The front half of a wave takes the inner side of its gate, the back half the outer one, which is about 5 m longer. So melee minions stay in front. The odd one alternates from wave to wave. When a hero stands in the way on its side, a minion goes around the other one, unless both are blocked | Default |
| R53 | 08, 10 | After a return, immunity ends after 2 s, or on the tick after he starts an attack or his middle is 3 m or more outside the fountain disc, whoever moved him. A guard or a dash is no attack | Default |
| R54 | 08 | Who hurt a hero is forgotten when he dies, so an old fight never pays twice | Default |
| R55 | 08, 10 | What is earned on the tick that ends the match still counts. After it nothing is paid | Default |
| R56 | 08 | A fountain is no killer. The kill goes to the last enemy hero who hurt him within 8 s, otherwise to nobody (follows R23) | Default |
| R57 | 09 | Ember's bolt is 0.2 m wide. It leaves when the target is within 6 m, also behind a wall, and the wall takes it | Default |
| R58 | 09, 32 | Camps walk through heroes and minions and stop only at walls, so nobody can block one from going home | Default |
| R59 | 09 | Abilities get their own share of damage against camps: Jinwoo's Q 36% (measured on the first route, any value from 33 to 39 gives the written times), Braum's Q 140%. **Fallen with T-068**, see R82 | Default |
| R60 | 07 | A hero is in the overtime ring when his middle is within 5 m of the centre, edge included, judged after movement and deaths of the tick. The count belongs to the team. A hero still immune after a return counts too | Default |
| R61 | 07, 32 | Both teams always see who holds the ring and how far they are, even when they do not see the heroes in it. Otherwise nobody can contest in time | Default |
| R62 | 04, 06 | An attack order on someone the team does not see is answered like one on nobody. Structures are always seen | Default |
| R63 | 04 | Who loses sight of his target walks to where it was last seen. If it is seen again before he is there, he attacks again, unless there was another order. What happens to it out of sight changes nothing he does | Default |
| R64 | 11, adds to R34 | Losing sight does not stop a windup. The blow lands within reach plus 250 mm, seen or not, and the attack is spent. The attacker is not told what became of someone he does not see (hero on hero: R98) | Default |
| R65 | 08 to 15 | `docs/VISION.md` outranks the BUILD numbers of the spec: pace learned from League and Dota (T-061), trees that give and take (T-062), every ability tested against every other (T-063) | Michael, 22 December |
| R66 | 14, 38 | Brace is a stance of 30 ticks: half speed, facing locked, no basic and no other ability until it ends, a stun ends it. It also weakens frontal hits that cannot be blocked. The walking share of a cast is a cap, a slow does not come on top | Default |
| R67 | 14, 38 | Shoulder keeps its full 9 + 5 ticks even when it hits early, ends where the bodies touch, and hits someone already touching him in front. A guard stops damage and stun, the body still stops him. Two who charge each other both hit | Default |
| R68 | 12, 17, 36 | Lost Ark's Striker and Breaker are the compass for Jinwoo's look and motion, learned from and never copied. Game systems come before art: art gets one builder and never blocks a game ticket (`docs/VISION.md` point 4) | Michael, 22 December |
| R69 | 12, 14, 38 | A dash without a hit goes through heroes and separates only at its end. It never pushes anyone on the way (found by the matrix: a dash carried a foe 2 m) | Default |
| R70 | 12 | Dragon Kick's slide stops at a body and pushes nobody | Default |
| R71 | 14, changes R67 | Shoulder shows itself for 3 ticks before it moves. Its 5 ticks of recovery count from the contact, not from the longest possible charge | Default |
| R72 | 10, 14, adds to R66 | A perfect block pays: Braum may act at once after it, and the brace lasts until he does or its 30 ticks are over | Default |
| R73 | 04, changes R38 | A cast pressed in the last four ticks of a stun or root is kept and starts after it, as in his own recovery. A stun that begins still clears what waited before it | Default |
| R74 | 14 | The speed from Kite's Turn comes only from blocking a hero's hit, like Jinwoo's bonus | Default |
| R75 | 14, 38 | A stronger next basic counts from the end of the dash. The attack must start in time, a cancelled one keeps it, and only a release uses it up | Default |
| R76 | 14 | A first target who blocks a piercing shot still counts as the first | Default |
| R77 | 38 | Speed bonuses come before slows, and half of the hero's own speed is always left | Default |
| R78 | 08 | A missed last hit pays half (8, 10, 16) to the nearest living enemy hero of the minion within 10 m, ties to the lowest seat, once for each minion. Replaces "nothing" | `docs/design/PACE.md`, 22 December |
| R79 | 08 | The price of a hero is 60 to 300 gold by the formula in PACE.md. It is shutdown, help for the team behind and protection of the weakest in one. Replaces 120 | `docs/design/PACE.md`, 22 December |
| R80 | 07, 08 | A gate has 2,400 HP and pays 60 gold at 75, 50 and 25% HP, shared by living enemies within 12 m, and 60 to each hero of the team when it falls | `docs/design/PACE.md`, 22 December |
| R81 | 07, 08 | Death costs 8 s and 1 s more for each 45 s played, at most 25 s. Ranks cost 250, 350, 450, 550, 650, 750 gold and give 40 HP and 3% each | `docs/design/PACE.md`, 22 December |
| R82 | 09 | Camps have 2,400, 2,700 and 3,000 HP and hit for 40, 60 and 50, bite and bolt get a tell of 15 ticks. Fang stands still during it and bites whoever is still within 2.8 m. Abilities hit them in full, only Braum's Q has 180%. R59 falls when T-068 merges | `docs/design/PACE.md`, 22 December |
| R83 | 09, 10 | A perfect block breaks a camp: 60 ticks on its knees, double damage from everyone. Hits from beyond 7 m of its home do nothing, its 2 s of patience add up until it has gone home and healed, and a tie keeps the target or takes the intruder | `docs/design/PACE.md`, 22 December |
| R84 | 10 | The Smith strikes at +4, +12, +20, +28 and +36 s, stays 44 s, and sends 1, 2, 3, then 4 rams by visit. The claiming team carries the Forged Guard for 60 s or until death | `docs/design/PACE.md`, 22 December |
| R85 | 08, 09 | The price of a hero is shown to all as a sign in three steps, renewed only at each full 30 s of the clock, so it cannot betray a camp taken unseen. The number shows only when it is paid | Review of T-061, 22 December |
| R86 | 14 | "Never reflect player attacks" stays true for Braum's own W. The Forged Guard is the one exception, for any hero who carries it | Review of T-061, 22 December |
| R87 | 07, 10, 38 | The last visit of the Smith ends at 12:14. Cases T02, T03, T12 and T24 follow `docs/design/PACE.md` | Review of T-061, 22 December |
| R88 | 08 | The price on a head works as League's bounty system does: same structure and math, only the amounts scaled. It helps the team behind and acts only when an enemy is too far ahead. Amounts x 0.4, whole kill 120, shutdown up to 280, cut away unless the victim's team leads by 2 to 8% gold. League hides its thresholds, so these are ours. Left out: first blood, smaller early assists, base gold that rises with level. Replaces the formula of R79 and the sign of R85 (T-076) | Michael, 22 December |
| R89 | 09 | Camps leash as in League: you hold one only from nearly on top of it, and a little too far out it loses interest, walks home and heals. Ring 4.0 m around its home, hits from outside it do nothing, patience 1 s, full again after 2 s inside, cannot be hurt on the way home. Patience stands still while it kneels (R83). Fang starts to bite at 2.2 m. Replaces the 7 m edge and the 2 s of R83 (T-068) | Michael, 22 December |
| R90 | 04, 21 | The game is built and tuned for 10 to 80 ms. Above 100 ms it stays playable, but nothing is made worse for the others because of it, and high ping must never be an advantage. Limits come from T-077 | Michael, 22 December |
| R91 | 17, 36 | Jinwoo's second model is accepted for V1. Moves, punches and effects now matter more than the model | Michael, 22 December |
| R92 | 08, 21 | Deaths and return times of heroes are public. Gold is seen only by its owner, until the bounty (R88) says otherwise | Review of T-059, 22 December |
| R93 | 21 | Minion numbers are counted per team, so a number betrays nothing. A new kind of announcement reaches nobody until someone decides who may know it | Review of T-059, 22 December |
| R94 | 08, 21 | Half pay (R78) is paid only when the team sees the minion die, or it would betray an unseen death. That a kill's pay lets you estimate the other team's gold is accepted | T-059, 22 December |
| R95 | 21 | The server never goes back in time for a laggy player, and no delay is added for the better line. What arrives late happens late | `docs/design/PING.md`, 22 December |
| R96 | 05, 18, 21 | Whatever is meant to be blocked by looking gives at least 12 ticks of warning. A ping sign from 100 ms, a warning before the queue from 140 ms, and nobody is removed for his ping | `docs/design/PING.md`, 22 December |
| R97 | 09, 14 | The 10% around the first round of the jungle holds for the heroes meant for it, today Jinwoo and Braum. Everyone else must be able to finish it alive. Kite is slower and gets no share of his own | T-068, 23 December |
| R98 | 05, 11 | A melee hero whose hero target walks out of reach during the windup steps after him, and the blow lands up to 0.35 m past the reach, so nobody just walks out of it. A dash still does. On minions, camps and for minions it stays 0.25 m without a step. Until T-090 merges: 2.0 m and no step. Changes R64 and the 0.25 m of section 11 | T-082, T-090, 23 December |
| R99 | 09 | An archer may clear a camp nearly unhurt by circling inside the ring and clicking well. It is slower than a jungler and it is what archers are for | Review of T-068, 23 December |
| R100 | 22 | A bot of regular strength plays a leaver's hero fully, not only retreating and defending, so his friends keep a real match. He gets the seat back at once when he returns | T-081, 23 December |
| R101 | 10, 12 | Jinwoo's W needs no split-second timing. He puts both arms up like a boxer and parries whatever comes from the front for 2.5 s. No punching meanwhile, slower steps. Replaces the 6-tick window for him (T-092) | Michael, 23 December |
| R102 | 12 | Dragon Kick is a skill shot and stays one: aimed, it can miss, and a miss does nothing. It looks like this: up into the air, a flip, the leg strikes down and shoots the dragon (T-093) | Michael, 23 December |
| R103 | 17, 18 | His idle is a fighter's stance with the hands up, swaying. Punches, Q, E, attacking on the move and death are fine. Fine polish of visuals waits until the game is built | Michael, 23 December |
| R104 | 35 | A free licence counts only when whoever made the thing gives it, and that sentence is quoted beside the file. A mark set by an uploader or an archive is not enough. Rights are checked before the first commit, because the repo is public | Review of T-089, 23 December |
| R105 | 05, 08 | The game has stats, a shop and items, built like League's system and scaled to our match length. Gold buys items, items raise stats, most have a passive. Replaces "no shop", "no armor" and ranks bought by gold, once `docs/design/STATS.md` and `ITEMS.md` are approved and built | Michael, 23 December |
| R106 | 08, 13 | Skill trees are written in stats and scale with items. Jinwoo: Iron Body (tank) and a damage tree with a clearer name than Asura. Braum: Vanguard and Warrior only. Kite: Hunter collects heads for capped stacks, Longbow is the safe one. The first draft of T-062 is not built | Michael, 23 December |
| R107 | 39 | When the hero pick runs out, a player gets the hero he was looking at, the recommended one only if there is none. A new match starts when everyone still in the room says yes | T-094, 23 December |
| R108 | 12 | Dragon Kick leaves on tick 12, not 27. The price for being hard to dodge is paid in width, then damage, then cooldown, never in the release (T-092) | Michael after his first whole match, 23 December |
| R109 | 12, 14 | A guard goes where the cursor points, at once, and the body stays turned that way until it ends, whichever way he walks (T-092) | Michael, 23 December |
| R110 | 23 | A match against bots starts with the easy ones. The levels are tuned to people, with Michael's matches as the measure (T-097) | Michael, 23 December: "this bot is the greatest player of all time" |
| R111 | 22, 28 | Michael tests only big milestones, never single fixes. The next one is the "Big test" in `docs/ROADMAP.md`. Until then our own tests, bots and reviewers judge how it plays (T-098). No ticket may wait for him to play. The Unity build check on his PC runs in batches and needs nothing from him | Michael, 23 December |
| R112 | 28 | Art gets a second builder, because the big test needs three finished heroes. It still never blocks a game ticket. Changes R68 in that one point. Nine builders at most, one of them for our playtest | Michael, 23 December: "spin up sub-agents, as fast as possible without sacrificing correctness" |
| R113 | 21 | Errors up to 1.3 m glide into place, under 0.5 m within 100 ms and larger ones within 200 ms. Only what is beyond 1.3 m hops. Every error of 0.5 m or more is still counted against the old limits. Replaces "snap larger errors" of SPEC 21 | `docs/design/PING.md`, T-085, 23 December |
| R114 | 06 | Brush lies back in the jungle, 8 m from the road, a third of the old room: no basic attack reaches the lane from inside. Whoever attacks out of brush is seen as long as he stays in it and for 1.5 s after. Replaces place, size and the plain 1.5 s of SPEC 06 (T-096) | `docs/design/BRUSH.md`, 23 December |
| R115 | 19, 21 | Who took a takedown and who helped is public at once, as in League. Last hits of the enemy, damage and gold are shown only at the end | T-099, 23 December |
| R116 | 10, 12 | Jinwoo's block lasts 75 ticks at half speed, 60 degrees to either side, 10 s from the press. W again after 8 ticks, an attack, another ability or a stun ends it. Dragon Kick is 2.0 m wide. Alone he beats Kite 97 in 100 with it: accepted until stats and items exist, then his numbers are set anew | T-092, 23 December |
| R117 | 10 | What a block absorbed is counted before armor and magic resist. Buying defence never makes a good block pay less | T-102, 23 December |
| R118 | 08, 06 | Experience comes for every enemy minion that dies within reach, seen or not, as in League. That it tells the player of the death is accepted. Gold keeps its rule (R94) | T-102, 23 December |
| R119 | 08 | Whoever lands the last hit gets his share of the experience, however far away he stands | Review of T-102, 23 December |
| R120 | 04, 12 | Recall ends a block and starts at once, like any other order | Review of T-092, 23 December |
