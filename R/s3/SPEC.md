# Project Relay | Solo V1

**Canonical product and implementation specification · 22 December 2026 · Michael Konrad**

This single file supersedes all earlier decks, scripts and team briefs for implementation. It is sufficient to decompose the build without loading another Relay document. No workflow, staffing or agent scheduling policy is prescribed. No source project, purchased kit, Steam entitlement or successful runtime test is implied.

**V1 means six playable heroes distributed through Steam Playtest.** Six people can install independently, form two teams of three, pick any of six free heroes, play Crossroads to a valid result, reconnect and opt into a rematch. Friends can use codes in one scheduled region. Mirrored picks across teams are legal. The three-hero build is a checkpoint only. A private executable, bot match, application submission or public Early Access page alone does not fulfill V1.

| Decision | Binding scope |
|---|---|
| Play | Top-down 3D PC MOBA. Right-click movement, QWER, two independent lanes and one jungler per side. Three camps per half, one contested Smith, gates and core. No support-only seat |
| Roster | Jinwoo, Braum, Kite, Sable, Vex and Mira. Six basic attacks, 24 active abilities, 12 branch options and 24 upgrades. Choose one branch and one descendant per match. A third branch is possible later |
| Delivery | Windows x64 client from the Steam Playtest child app, Linux x64 dedicated matches, one regional service. Authenticated private rooms first. No dependence on a public queue |
| Technical baseline | Unity 6.3 LTS, C#, URP, isolated integer simulation, Steam Networking Sockets and separate HTTPS control service. See 34 and 39 |
| Money | Up to USD 1,000 upfront for a cohesive art kit, separate from the existing USD 1,000 monthly testing ceiling. No purchases authorized by this document |
| Later | Public matchmaking pool, more regions or heroes, ranked, commercial Early Access, monetization, permanent progression, other modes. Preserve relevant future constraints in 03 and 28 |

### Read only what the feature needs

1. Section 02 contains the JSON dependency graph. Section 42 lists the corresponding acceptance bundles and scope. Feature IDs can become parent tickets or be split further.
2. Sections 03–23 define gameplay and software. Sections 34–41 specify the engine, assets, animation, kits, edge cases, service, distribution and additional verification. Section 43 indexes historical research.
3. Sections 26 and 41 together are the acceptance suite. Section 40 defines the V1 release decision. Sections 25, 27–29 and 33 separate measurement, forecasting and future commercial decisions.
4. Order of authority is the six-hero Steam Playtest scope above, explicit LOCK decisions, then specific rules in 34–42, then sections 00–33. A named ability overrides a shared default unless an explicit integration ruling applies. Films and outside references convey intent only. Test fixtures use controlled starting states. Unknowns in 40 have bounded fallbacks.

**Ready for implementation planning.** All gameplay values labeled BUILD are concrete prototype defaults. No balance, graphics quality, host capacity or platform approval is certified. Scope is fixed for this edition. The six-month date is a forecast to test.

## 00 / Master specification and reading guide

**Solo V1 · six-hero Steam Playtest edition · 22 December 2026**

**Visual target.** An original 3D world viewed from above, with sculpted terrain, rigged heroes and weight behind every hit. League of Legends and Dota 2 are references for camera distance and readability. Every film, frame, drawing and interface mockup here is a rough concept. Use them to discuss decisions and timing only. Michael has yet to approve a production art sample.

**What changes during a match?** Pick your hero before play. Watch your opponent, then choose a branch of your skill tree during the match. Upgrade that branch later. Your choices reset for the next match. See 13 for a Jinwoo mirror match.

Project Relay is the working title. Crossroads is its first map and only launch ruleset. Six players fight across two lanes and a contested jungle. Win a duel, buy time for a rotation and take a gate while the other team is somewhere else. Destroy their core to win.

This document replaces conflicting concept decks. Read 01 first, then the capability index in 02. Numerical rules below are precise enough to implement a first playable build. They are not live balance findings. The linked research supports production methods, not Relay's invented numbers.

### Decision language

- **LOCK** records Michael's design direction. Change it only with product approval.
- **REF** reproduces an earlier demonstration, including its example values. Preserve the replay fixture when tuning the game.
- **BUILD** is the proposed implementation wherever no other label appears. Implement behind versioned data. No further design meeting is needed for reversible prototype work.
- **GATE** requires evidence and an accountable human decision before the stated release or spend. Unknown results remain unknown.
- **OUT** excludes scope from this build. Do not create hidden modes, queues or content dependencies.

### Navigation

| Read | Purpose |
|---|---|
| 01–03 | Product, capabilities and the path from launch to rematch |
| 04–09 | Input, simulation, map, lanes, economy and jungle |
| 10–15 | Boss, hero rules, Jinwoo, both trios and skill trees |
| 16–19 | Interface, art, animation, effects, audio and accessibility |
| 20–24 | Engine, service contracts, reliability, component interfaces |
| 25–29 | Measurement, acceptance, six-month plan, launch and decisions |
| 30-33 | Sources, demo files, edge rules and design review |

Implementation uses the coordinates in 06. Prior PDFs and films are optional illustrations only. No manual transcription from a video is required.

## 01 / Product contract

**LOCK** PC first, top-down, mouse movement, QWER abilities, 3v3. One independent solo lane, one independent carry lane, one jungler per team. No compulsory support, shared bottom lane, support-income item or third-person mode. The jungler can specialize for damage, initiation or protection. Nobody must give up their own economy to be useful.

**LOCK** Combine accessible laning, physical martial-arts combat, contested PvE and meaningful in-match RPG choices. A new hero should read as a familiar archetype before the player studies its tree. Every competitive option is available without payment. Monetization is deferred.

### Player promises and failure signals

| Promise | What to build | What must cause a review |
|---|---|---|
| Win a duel | Two independent sources of lane income | Repeated early 2v1s decide both lanes |
| Own a route | Three durable camps per side, invades and visible opportunity costs | Leaving after camp one dominates full clears |
| Outplay a boss | Both sides can answer a telegraphed attack | A single player captures every objective uncontested |
| Build a different fighter | Two role paths and a second choice without adding buttons | One route is a compulsory stat upgrade |
| Read the fight | Visible windups, brief contact and punishable recovery | Deaths cannot be explained from the replay |

**BUILD** Target 12–15 minutes. One scheduled region, invite rooms, six heroes and Steam Playtest. Solo testers may join a shared room by code. Matchmaking beyond the room is deferred.

**OUT** Extra arena modes, escort mode, 4v4, 5v5, the old one-lane Foundry, a dedicated healer slot, ranked seasons, mobile, controller certification, player trading, open voice chat, random power drops and permanent account stats. The early bell-themed Rook design is retired. Treat outside games as references for feel only. Ship original assets and names with documented rights.

## 02 / Product capabilities and dependencies

Michael is the sole human developer and product owner. P means product, N platform and networking, G gameplay and A art or audio. These letters elsewhere mark areas of expertise. They imply neither hires nor dedicated agents. Release coverage and independent human checks named in the public-release sections remain conditions for those activities. Do not count another model as a second human.

The JSON index maps features to stable sections and the original 24 test definitions in 26 and additional tests in 41. Dependencies describe what must exist to demonstrate a feature end to end. They impose no work order. A feature is a product boundary, never a staffing assignment. Additional acceptance conditions appear in 24 and 27.

```json
[
{"id": "sim", "requires": ["platform"], "sections": ["05", "20", "23", "32"], "tests": ["T19"], "outcome": "Seeded server state, stable command order, deterministic replay"},
{"id": "arena", "requires": ["sim"], "sections": ["04", "06", "17", "32", "38"], "tests": ["T01", "T23"], "outcome": "Navigation, team visibility geometry and fixed 3D framing"},
{"id": "jinwoo", "requires": ["sim"], "sections": ["04", "05", "11", "12", "13", "38"], "tests": ["T04", "T05", "T06", "T07", "T08", "T09", "T10"], "outcome": "Hero actions, guard, charge, execute and training target"},
{"id": "transport", "requires": ["sim", "platform"], "sections": ["20", "21", "22", "23", "34", "39"], "tests": ["T19"], "outcome": "Remote clients, authoritative commands and filtered snapshots"},
{"id": "duel", "requires": ["arena", "jinwoo", "transport", "visual"], "sections": ["04", "16", "17", "18", "21", "33"], "tests": [], "outcome": "Playable remote duel and visible hit feedback"},
{"id": "economy", "requires": ["arena"], "sections": ["07", "08", "09", "32", "38"], "tests": ["T02", "T03", "T13", "T14"], "outcome": "Two lane waves, six camps, shared match clock and victory"},
{"id": "trios", "requires": ["duel", "economy"], "sections": ["03", "11", "14", "16", "32", "38"], "tests": [], "outcome": "Six remote seats and mirrored Jinwoo, Braum and Kite"},
{"id": "smith", "requires": ["trios"], "sections": ["10", "18", "32", "38"], "tests": ["T11", "T12", "T24"], "outcome": "Parry, claim and one additional lane ram"},
{"id": "sessions", "requires": ["transport"], "sections": ["03", "19", "22", "23", "34", "39"], "tests": ["T16", "T20"], "outcome": "Invite, identity, seat recovery, void and idempotent results"},
{"id": "trees", "requires": ["trios", "sessions"], "sections": ["08", "13", "14", "15", "16", "38"], "tests": ["T15", "T21", "T22"], "outcome": "Two in-match choices with reconnect and reset for the first trio"},
{"id": "trial", "requires": ["smith", "sessions", "trees"], "sections": ["16", "17", "18", "19", "25", "26", "27", "33"], "tests": ["T17", "T18"], "outcome": "Internal three-hero trial, evidence for the first trio"},
{"id": "platform", "requires": [], "sections": ["20", "34", "39"], "tests": ["X01"], "outcome": "Versioned client, server, control service and clean build"},
{"id": "visual", "requires": ["platform"], "sections": ["17", "18", "35", "36"], "tests": ["X02", "X03"], "outcome": "One approved lane and rig, asset provenance and clip timing"},
{"id": "catalog", "requires": ["sim"], "sections": ["11", "12", "13", "14", "15", "37", "38"], "tests": ["X04", "X05"], "outcome": "Validated six-hero definitions and tree compilation"},
{"id": "fullroster", "requires": ["trios", "trees", "catalog", "visual"], "sections": ["11", "14", "15", "36", "37", "38"], "tests": ["X06", "X07", "X08", "X09", "X10", "X11"], "outcome": "Six selectable heroes and all final builds"},
{"id": "steam", "requires": ["platform", "sessions"], "sections": ["03", "22", "39", "40"], "tests": ["X12", "X13"], "outcome": "Child app identity, invite lifecycle and installable beta"},
{"id": "v1", "requires": ["trial", "fullroster", "steam"], "sections": ["16", "19", "24", "25", "26", "39", "40", "41", "42"], "tests": ["X14", "X15", "X16", "X17", "X18", "X19", "X20"], "outcome": "Six humans finish and rematch on Steam with all gates satisfied"}
]
```

| Discipline | Areas | Expected output |
|---|---|---|
| Creative direction, production and user research | P / G | Scope, weekly build goal, test cohort, decision log |
| Systems design, balance and economy | G / P | Rule tables, income model and tuning report |
| Combat design and gameplay engineering | G / N | Cast state machines, input logic and repeatable hit tests |
| Level design and encounter design | G / A | Navigable blockout, route timing, sight lines and boss script |
| Environment art and lighting | A / G | Modular kit, lane readability and camera pass |
| Character art, rigging and animation | A / G | Shared rig, silhouettes, authored poses, sockets and clips |
| Technical art, shaders and VFX | A / N | Import checks, effect budgets and performance captures |
| UX, interaction and UI | G / A | Screen flow, focus states, HUD, onboarding and accessibility |
| Sound design and implementation | A / G | Cue list, licensed sources, mixer and captions |
| Netcode, backend, build and operations | N / G | Server, session lifecycle, replay, monitoring and rollback |
| QA, automation and compatibility | N / all | Repro cases, CI artifacts and hardware test matrix |
| Community, safety and live service | P / N | Conduct rules, moderation queue, support hours and release sign-off |

## 03 / From first boot to rematch

For V1, replace Party and Search with the authenticated room in 39. The pool, preference assignment and waiting-time rules below are future design only. Ready through Results apply to both.

**BUILD** State sequence: Boot → Validate → Home → Party → Search → Ready → Select → Load → Live → Overtime if needed → Results → Home or Rematch. Use a single service-owned session ID. A disconnected player resumes the current state, never a fresh reward transaction.

| State | Entry and controls | Timeout or failure |
|---|---|---|
| Boot | Validate build, settings, platform identity and region | Retry, support link or offline training. Refuse incompatible live builds |
| Home | Play, Training, Heroes, Settings, Quit. Show current test hours | Offline status hides queue submission, keeps settings available |
| Party | Leader invites up to two friends. Everyone marks two preferred roles or Flex | Leader leaves: oldest member inherits. Never split a party |
| Search | One unranked pool. Show elapsed time, region and Cancel | After 120 s offer continued wait or return. No silent bot fill |
| Ready | Six accept within 20 s. Reveal assigned roles | Decline or timeout returns intact parties. Keep priority for acceptors |
| Select | 35 s simultaneous blind selection. One copy per team. Enemy mirrors allowed | Auto-pick available recommended hero, ties by stable ID |
| Load | Preload map, kits and effects. Verify content hash and six ready acknowledgments | Cancel after 60 s if missing any player. Restore parties |
| Live | 10 s countdown with camera, ping and aim only. Movement and casts unlock at zero | Reconnect rules in 22. Display network health |
| Results | Scoreboard, builds, report, invite and queue again | Keep the party. Re-enter only after everyone opts in |

Queue assembly enumerates intact party partitions summing to three per team. Respect region and a 120 ms estimated RTT ceiling. Prefer matched premade sizes. After 60 s permit a mixed-size match with explicit opt-in. Minimize total preference penalties (first 0, second 1, Flex 0, other 4), then oldest enqueue and stable account order. Require a role swap handshake before selection lock. No forced hero role restrictions. Private test codes bypass queue assembly, not authority checks.

## 04 / Controls, targeting and camera

**LOCK** Elevated top-down view of a fully 3D world and click movement. **BUILD** Orthographic camera, 55° down from horizontal, north up, no player yaw, no camera collision. Standard gameplay width 34 m at 16:9. Keep competitive world width constant across aspect ratios and use a centered 16:9 viewport with bars where needed. At 34 m width, orthographic half-height is 9.5625 m. Ground depth on level terrain is 19.125 / sin(55 degrees), about 23.35 m. Allow zoom inward to 26 m. Default follow with optional free pan.

| Action | Default | Contract |
|---|---|---|
| Move / attack | Right click | Ground routes to point. Visible hostile routes to attack range and repeats |
| Attack move | A then left click | Acquire visible enemy nearest cursor within 2 m, else advance and attack first in reach |
| Stop / hold | S / H | S clears buffered action. H holds position and attacks only in range |
| Abilities | Q W E R | Normal cast shows preview then left confirms. Quick cast on key press or release. W guard is immediate |
| Camera | Space / Y | Hold to center / toggle follow. Edge pan adjustable 0–30 m/s |
| Recall / interact | B / F | Recall channels 5 s to base. F channels the kneeling boss within 3 m |
| Information | Tab / Alt-click | Hold scoreboard / ping point, cooldown or objective |
| Communication | G radial / Esc | Danger, gather, push, retreat. Esc cancels target, then opens settings |

Project mouse onto flat gameplay plane. Target priority is explicit click, then smallest cursor distance, then lowest entity ID. Attack-move prioritizes heroes over creeps on exact ties. Never snap a skill shot to hidden enemies. Attack pursuit stops at last known position on vision loss. Point casts clamp to range. Invalid targeted casts cost nothing and display a reason.

One replaceable input buffer for the final 120 ms of recovery (four ticks). Movement before basic release cancels without damage or cooldown. After release it can cancel presentation recovery only. W can interrupt a basic before release. No movement cancels committed Q or R. Order acknowledgement appears locally within one rendered frame. Damage, cooldown and kills remain provisional until server confirmation.

## 05 / Simulation contract

**BUILD** One dedicated server per match. Fixed 30 ticks/s, positions in integer millimetres and scalar stats in integers. World distances below use metres. Positive x goes east, positive y north. Display time in seconds. Convert durations by ceiling once, then use half-open intervals. Six ticks from 100 includes 105 and excludes 106. A 0.45 s delay lasts 14 ticks. Frame rate cannot change outcomes.

### Resolution order per tick

1. Read validated commands in accepted tick, seat and sequence order. Reject duplicate or stale sequence numbers. Expire statuses, spawn scheduled waves and unlock choices.
2. Apply legal orders, including guard opens. Advance paths, resolve dashes and collisions, compute team vision. Release scheduled casts from actual origin using locked direction unless specified.
3. Sweep projectile segments against expanded collision radii. Sort hits by fractional time of impact, cast ID then target ID. Resolve guard, shields, damage, displacement and on-hit effects. Cancel channels on qualifying events.
4. Resolve deaths and credit from ordered damage. Already released projectiles persist. Apply rewards, evaluate both cores together, update overtime, write event log and publish filtered snapshots.

### Common combat rules

- Standard capsule radius 0.50 m. All ranges measured center to center. Movement normalizes diagonals. Heroes slide along walls and separate evenly. Minions yield to heroes. No friendly damage. No crit, mana, armor, random evasion or lifesteal in the slice.
- Damage = floor(base × attacker multiplier × target multiplier). Compute once per hit, minimum 1 for a positive damaging event. Perfect negation happens before reductions. Subtract oldest expiring shield first, then HP. A hit with any post-mitigation damage to shield or HP interrupts recall. Damage cannot heal. Shields cannot exceed 30% max HP combined.
- Slow uses the strongest magnitude and each source keeps its own expiry. Clamp move speed to 50% of base minimum. Root prevents voluntary movement and E. Stun interrupts channels and windups and disables movement, attacks and casts. Displacement stops at terrain. Reapplying identical control refreshes to the later end.
- Effects of a cast snapshot attacker bonuses on release. Cooldown starts at first committed cast. A canceled pre-release basic has no cooldown. Unless otherwise stated abilities cannot hit structures, can hit neutral monsters and cost no resource other than cooldown. No critical simulation depends on animation events.

## 06 / Crossroads blockout

**LOCK** Two mirrored roads, a connected jungle, three camps on each half, one central boss. One outer gate per lane per team and one core per team. The map is symmetric across x = 0. Draw it from coordinates before adding art. These are proposed dimensions, not survey measurements.

| Feature | West / blue coordinates in m | East / red and footprint |
|---|---|---|
| Playable bounds | x from -72 to 0, y from -40 to 40 | Mirror x. Closed outside bounds |
| Core / fountain | (-62,0) / (-68,0) | Core radius 3, fountain radius 4 |
| Team spawns | (-68,2), (-68,0), (-68,-2) | Solo, jungle, carry respectively |
| Upper road | (-62,0) → (-46,26) → (0,26) | Mirror and reverse to red core. Width 8 |
| Lower road | Same x, y negated | Width 8. Carry starts here |
| Gates | (-46,26) and (-46,-26) | Radius 2. Minions walk around intact structures |
| Camps 1, 2, 3 | (-27,13), (-39,0), (-27,-13) | Each clearing radius 5, leash 7 |
| Central pit | (0,0) | Radius 9. Four entrances at (±7,±6) |
| Brush | (-15,19), (-15,-19) | Mirror x. Each 6 wide by 3 deep |
| Sight walls | (-21,6) and (-21,-6) | Mirror x. Each 8 wide by 3 deep |

### Walkable mask and sight

Union the roads, base disc (radius 11), clearings, pit and 5 m wide paths between adjacent camps. Add connections from core to camp 2, camps 1 and 3 to nearest friendly gate and through their brush to lane at (-9,±26). Connect both outer camps to nearest pit entrance and both camp 2s to pit center. Mirror east. Subtract sight walls. Unused space is solid forest. Bake a 0.25 m grid, eight-way search without corner cutting, deterministic tie order north then clockwise. Validate capsule clearance and every connection.

Team vision = union of hero discs 12 m, minions 7 m, structures 14 m. Walls block sight. Brush hides occupants from sources outside that patch except within 2 m. Attacking from brush reveals for 1.5 s to enemies in sight range. Never send unseen live transforms. Last-seen markers fade after 3 s. Initial camp approach and transitions target 10 s and 5 s including positioning. Measure actual travel and adjust corridors before locking encounter values.

## 07 / Waves, structures and victory

**BUILD** First wave at 00:00, then every 25 s on both roads. Spawn the rear unit 4 m down the road. Place the others forward at 1.2 m spacing, three melee leading, then two ranged, then any rams. March 4 m/s. Profile steering separately from global routing [S10]. Acquisition radius 6 m. Prioritize a hero damaging an allied hero within 5 m for 2 s, then hostile wave, hero, gate, core. Within priority choose nearest then ID. Return to road beyond 7 m pursuit. No jungle pursuit.

| Unit | HP | Damage / interval | Range / special |
|---|---:|---|---|
| Melee minion | 360 | 26 / 1.3 s | 1.4 m |
| Ranged minion | 230 | 32 / 1.5 s | 5 m, projectile 15 m/s |
| Siege ram | 850 | 65 / 2 s | 3 m, twice damage to structures |
| Gate | 3,000 | 145 / 1 s | 9 m, projectile 20 m/s, cannot parry |
| Core | 4,500 | 175 / 1 s | 9 m, same defense logic |

Gate and core prefer minions, then nearest hero. Switch to a hero damaging a defender in range for 2 s. Without an opposing wave within 9 m, take only 15% incoming basic damage. Core immune until either friendly gate falls. A surviving gate still fires. No gate regeneration or objective backdoor via damaging spells. Fountain restores 20% max HP per second to allies and deals 500 unguardable damage/s to enemies in its disc, tick every 0.5 s.

### Closing clock

First ram at 10:00, then every second wave. The last boss expires at 12:06 if unclaimed. Stop new spawns after 11:30. Core at zero ends play immediately after the tick. At 15:00 compare remaining core HP, then sum of gate HP. Higher wins. On an exact tie remove boss, stop waves, freeze structures and clear minions. Center radius 5 becomes a capture ring. Accumulate five consecutive seconds with only your living heroes inside. Empty or contested resets progress. First capture wins. At 16:00 declare draw. Simultaneous core destruction is a draw.

Respawn = 5 + floor(elapsed seconds / 90), capped at 15 s, measured at death. Clear temporary effects, retain choices and earned gold, cooldowns keep ticking. Revive full at assigned spawn with 2 s immunity ending on offensive action or leaving fountain. No surrender vote in the first slice.

## 08 / Income, power and progression

**LOCK** Both lanes farm. Jungle gets its own economy. Competitive power resets each match. No mandatory support subsidy. **GATE** Michael has not chosen a permanent item system. This proposed baseline gives gold a measurable purpose without committing to a shop.

| Source | Personal gold | Attribution |
|---|---:|---|
| Passive | 1 per second from 00:10 | Each player, alive or dead |
| Melee / ranged last hit | 16 / 20 | Last damaging hero only. No proximity duplications |
| Ram | 32 | Last hit. A boss-granted ram follows the same rule |
| Neutral camp | 80 | Hero landing the killing blow, either team |
| Hero takedown | 120 | Final hero hit, or most recent damaging enemy in 8 s if environment kills |
| Assist | 40 total | Split across other damaging or controlling heroes in last 8 s. Remainder to lowest ID |
| Gates, boss and core | 0 | Map pressure is the reward |

Five ordinary last hits = 88 gold per wave. A perfect 75 s lane earns 264 from three waves against 240 from three camps on first clear. This comparison excludes travel, passive gold and later respawns. Structure and minion last hits award nobody if no eligible hero exists. No XP or level curve in the baseline. Display lifetime earned gold, never imply it is spendable.

**BUILD** Each 400 earned gold grants one rank, up to six. Each rank adds 25 max and current HP if alive and 2 percentage points to outgoing basic and ability damage against heroes and lane units. Add these points to temporary attack bonuses before multiplying. No camp, boss, execute threshold, shield or tower scaling. Recalculate at end of tick. Level-zero demonstration mode disables rank gains. If gold leads dominate, halve rank bonuses first.

**LOCK** Players choose a skill tree branch during each match and upgrade it later in the same match. **BUILD** R unlocks at 01:30. Choose a branch at 02:00 and one upgrade on that branch at 06:00, including while dead. Both players can mirror a hero across teams and diverge. Account record stores completed matches and hero use only. Cosmetic titles may come later. No unlock costs or persistent stat gains.

## 09 / Jungle routing and the cost of leaving

**REF** Each half has three camps. First spawn 00:10. Target first-clear attack times 18 / 20 / 22 s, two 5 s transfers and 80 gold per camp. Respawn each 90 s after its own death. Examples below exclude passive gold. **BUILD** Creature details and tuning rules are test candidates.

| Camp | HP | Attack pattern | Player answer |
|---|---:|---|---|
| 1 / Fang | 1,800 | Bite 16 every 2 s, 1.8 m | Circle between basic attacks |
| 2 / Shell | 2,000 | Slam 24 every 3 s, 3 m radius, 0.7 s tell | Move out or time a guard |
| 3 / Ember | 2,200 | Bolt 20 every 2.5 s, 6 m, 12 m/s | Sidestep or block |

Aggro first attacker. Target highest damage over trailing 4 s within leash, nearest then ID on ties. Move at 3 m/s. If dragged over 7 m from home or no valid target for 2 s, disengage, return invulnerable at 6 m/s and heal to full on arrival. A kill restores 12% of killer's maximum HP. Camp timers are team-visible after observing a death. An empty site without a witnessed death shows unknown time. No global steal announcements.

**BUILD** A reference attacker dealing sustained 100 damage/s gives those durations. Real attack cadence and skill usage differ. No secret damage caps. Benchmark every intended jungle hero with a recorded normal rotation. If the median route misses by more than 10%, adjust monster-only coefficients per ability first. Report fastest, slowest and post-clear HP. Never tie protection choices to inferior monster scaling.

### First route fixture

- Blue starts hitting at 0:10. Kills at 0:28, 0:53 and 1:20. First respawn 1:58. That leaves 38 seconds before camp 1 returns, less time needed to get back.
- Red detours for 24 s after the first kill. No takedown. Camps 2 and 3 fall at 1:17 and 1:44. At 1:20 the difference is 80 camp gold. If nobody invades, gold catches up at 1:44. The second and third respawns are still delayed.
- A successful gank may justify the detour. Log forced recalls, lost wave value, structure damage and stolen camps. If the first farm window still allows repeated ganks, test shorter respawn delays and compare cycle slack before adding more HP. Longer respawns can create more free roaming time.

## 10 / The Smith and contested PvE

**LOCK** Contested PvE should create a PvP decision a solo laner can sometimes decline. **BUILD** One neutral boss. Keep ordinary lane pressure meaningful. No permanent raid buff.

| Event relative to spawn | Server rule | Presentation |
|---|---|---|
| -15 s | Warn all players | Pit timer and single low bell |
| 0 s | Open at 02:30, 05:30, 08:30, 11:30 | Three strike pips, two unbroken seals |
| +4, +16, +28 s | Begin 1 s windup on nearest living hero inside pit, ties by ID. Skip empty target | 2 m wide line, 12 m long. Aim follows until final 14 ticks |
| Release | Wave travels at 18 m/s. First hero collision consumes wave. Deal 180 and push 1.5 m if unanswered | Arrow along line, percussive strike |
| Perfect W | Negate hit. Break one seal. Fire return after 14 ticks along cursor direction captured at guard | Bright return line and team-colored chevrons |
| Second break | Kneel, cancel pending attacks. F within 3 m channels 2 s | Visible contest circle and progress |
| +36 s or claim | Expire event. Unclaimed rewards disappear | Announce outcome, reset seals |

All heroes have a 6-tick perfect opening on W against the Smith. Face the source automatically for this encounter only. Guard input carries a separate aim vector. No W ready means dodge or absorb. The first eligible defender owns the return. A return travels 15 m, speed 20 m/s, width 2 m. It hits each opposing hero once for 12% max HP rounded down, nonlethal, with 1.5 m push. It can be blocked but never reflected again or converted into a charge. It ignores structures and minions.

Damage from an enemy hero to HP or shield, displacement, death, moving, releasing F or casting breaks the channel. Simultaneous completions use start tick then ID. Log ties by team to check for systematic seat advantage. First completion wins. At exact expiry, timeout wins. Winner receives a single additional armored ram in the next wave of the lane selected by the claimant's last ping during the channel, default lane with least road distance from a friendly minion to the next intact enemy gate or exposed core, missing waves count as infinity, ties upper. Show selected lane to both sides. Cap at one bonus. A normal ram may coexist.

## 11 / Roster and ability grammar

**LOCK** Original, readable archetypes. **BUILD** The early six-player checkpoint uses three heroes, mirrored across teams. Steam Playtest requires all six. Jinwoo, Braum and Kite cover jungle, solo and carry respectively. Test role swaps. A, B and C below are roster identifiers, not input keys. Only Jinwoo has a concept motion study. All six are required. Numbers remain prototype defaults.

| ID | Hero / role fantasy | HP | Speed m/s | Basic damage / range / period | Windup / projectile |
|---|---|---:|---:|---|---|
| A | Jinwoo / counter brawler | 1,200 | 5.5 | 100 / 2.0 / 1.0 s | 0.20 s / contact |
| B | Braum / shield warrior | 1,500 | 5.0 | 92 / 2.2 / 1.10 s | 0.27 s / contact |
| C | Kite / skirmishing archer | 980 | 5.4 | 76 / 7.0 / 0.85 s | 0.20 s / 22 m/s |
| D | Sable / control mage | 1,020 | 5.1 | 68 / 6.0 / 1.05 s | 0.23 s / 18 m/s |
| E | Vex / mobile assassin | 1,080 | 5.8 | 86 / 1.9 / 0.90 s | 0.17 s / contact |
| F | Mira / battle mystic | 1,140 | 5.2 | 79 / 5.5 / 0.95 s | 0.20 s / 19 m/s |

### Shared defaults

All unspecified active windups are 0.20 s and recovery 0.15 s. W is instant, no recovery unless explicitly stated. E dashes start immediately, cannot cross walls, stop at walkable edge and have no immunity. A shot is a straight 1 m wide projectile at 20 m/s hitting first hostile unless marked piercing. Ranged basics track until hit, lost vision or 2 s lifetime. Melee release rechecks reach with 0.25 m grace. A whiff consumes the attack period. Circular effects hit each target once unless explicitly ticking.

Heroes use three normal keys plus an ultimate. No additional passive damage stacking for Jinwoo in this build. Perfect blocks stop the triggering control as well as damage. All enemy basics, standard shots, contact attacks and neutral spells are blockable. Ground damage, tower attacks, true execute resolution and damage over time bypass the perfect window. Unless individually specified, missed W has no lingering protection. Death clears owned zones and tethers but leaves released shots alive.

## 12 / Jinwoo, the martial artist

**LOCK** Muscular adult East Asian martial artist with windswept dark hair, visible cloth wraps, heavy articulated gauntlets, sleeveless dark gi and crimson sash. Steel and gold knuckles, red energy, close combat, powerful physical contact. No bells, shield or support-only transformation. Two offensive paths. Use the concept for silhouette and the film for rhythm. The film uses a simplified stand-in.

| Input | REF behavior | BUILD implementation |
|---|---|---|
| Basic | Alternating punches, 100 each | Alternate lead arm only after release. One-second period |
| Q / Hundred Fists | 4 × 55 and a 200 cross = 420 | 7 s cooldown. Direction locks on press. Hit ticks 5, 14, 23, 32, 48. Recovery through tick 56 |
| W / Perfect Counter | Absorbed damage becomes bonus damage | 10 s cooldown, 6-tick opening, frontal ±60°. Ignore one eligible hit. No lingering shield |
| E / Phantom Step | Two directional dashes | 4.5 m in 7 ticks, cursor direction including backwards. Minimum 9 ticks between casts. One charge returns every 240 ticks in series |
| R / Dragon Kick | Airborne spin, kick, fire dragon and execute | 55 s cooldown. Rise on tick 6, spin 360°, kick at 24, release at 27, land at 36, recover through 44 |

Q hits all hostiles in an 80° cone to 2.8 m. Final strike extends to 3.2 m. Each hit rechecks. A well-timed stun before the cross ends the sequence. No self-cancel into E during the flurry. W negates one blockable hit before shields. Record the integer damage the defender would take after reductions. Grant +10 percentage points per completed 75 absorbed, capped at +40%, for 210 ticks. A smaller block still negates damage. Replace rather than stack. Only enemy hero and primary boss hits grant power. No self, gate, reflected wave or camp charge farming.

R moves Jinwoo 2 m forward on a clear path. Vertical height is presentation only. He remains targetable. Stun before release cancels, no refund. Fire dragon is a 2.5 m wide projectile, 15 m range, 18 m/s, stops at first hostile hero or wall. Ignore minions. One hit only, no separate kick damage. Apply 300 base, evaluate remaining HP after mitigation and shields. For a surviving hit target with actual HP damage, execute if 100 × HP < 15 × maxHP. At exactly 15% survive. A perfect block cancels the execute. No monster or structure executes.

## 13 / Jinwoo reference replay and choices

**REF** Playback length 23.5 seconds. Capture at zero rank, no skill tree, R unlocked, static 1,600 HP training target. This is a damage ledger and animation reference. The film cuts normal travel and presentation timing. Use simulation ticks in 12 for live play.

| Time in film | Event | Target HP after | Expected feedback |
|---|---|---:|---|
| 01.50, 02.55, 03.60 | Three basic hits | 1,300 | Alternate hands, show 100 each |
| 05.05–06.53 | Complete Q | 880 | Four lighter contacts and one heavy cross |
| 09.40 | Guard a frontal 300 | 880 | Jinwoo stays at 1,200. Display 300 blocked, +40% for 7 s |
| 11.00, 12.00 | Two buffed punches | 600 | Each reads 140 |
| 13.46, 15.35 | Backstep out of blast, dash back | 600 | Two charge pips consumed. No invulnerability |
| 15.80 | Last buffed hit | 460 | Third 140, buff ends at 16.40 |
| 20.63 | Dragon arrives | 160 | Threshold marker at 240, one damage event |
| 21.18 | Execute presentation | 0 | Server already resolved death on impact |

### Jinwoo skill tree / choose a branch at 02:00 and an upgrade at 06:00

Imagine both sides pick Jinwoo. You keep missing the last punch against a mobile rival, so you choose Asura to finish faster. The other Jinwoo picks Iron Fist to push you away from the boss. At six minutes you can improve your chase or your punch damage. Your rival can improve knockback or strike faster after a parry. Neither player changes heroes.

**Asura** compresses Q hits to ticks 4, 11, 18, 25, 37 and recovery through 44. Finisher falls to 160. Choose Pursuit (hitting a hero with the finisher removes 45 ticks from an active E recharge once per cast) or Barrage (each early Q hit gains 8 damage but the cone narrows to 60°).

**Iron Fist** replaces the flurry with a 0.65 s committed strike, 370 damage, 3 m by 1.8 m straight strip, knockback 1 m. Same cooldown. Choose Faultline (push 2.5 m instead, damage 335) or Reversal (after a successful hero parry the next strike within 3 s winds up in 0.35 s, then consumes the effect).

The opponent sees split red streaks for Asura and a single solid gold knuckle glow for Iron Fist. Display the actual changed button and its before/after values. A pending Q keeps the original definition until completion.

## 14 / Starter teammates and jungle flexibility

**BUILD** Cooldowns in seconds. These are test kits, not individually approved heroes. Every build must farm independently. All W perfect windows also obey 10. Against normal attacks they negate one blockable hit from the front ±60°.

### Braum / frontline warrior

- Q Sweep, 6 s. 110° arc out to 3.2 m deals 155 and slows 25% for 1.2 s. Deals 1.4× to camps.
- W Brace, 10 s. After the 6-tick opening, reduce frontal damage by 35% for 0.8 s. Can move at half speed. Never reflect player attacks.
- E Shoulder, 12 s. Dash 4 m in 0.3 s. Stop on first hero for 100 and 0.5 s stun.
- R Rampart, 55 s. After 0.55 s create a 5 m by 0.5 m wall perpendicular to aim within 6 m for 2.5 s. Deal 170 within 1 m of line and move occupants to nearest clear side. Reject placement overlapping a core, gate or spawn. Minions replan. Projectiles stop.
- **Vanguard** E extends to 5.5 m, loses 30 damage. Choose Impact (+0.25 s stun) or Rally (allies within 4 m gain 15% speed for 2 s on contact).
- **Warden** E becomes a targeted 6 m rescue dash to an allied hero, shield 165 for 2 s on arrival. No stun or damage. Choose Escort (shield also grants 20% speed for 2 s) or Anchor (Braum also gains a 100 shield for 2 s).

### Kite / ranged carry

- Q Thread, 6 s. Piercing 10 m shot, 145 to first, 95 to every later target. W Turn, 11 s. Negate one frontal hit and gain 25% speed for 1 s on success.
- E Vault, 10 s. Move 3.8 m toward cursor in 0.25 s. Next basic within 2 s gains 1 m reach. R Rail, 50 s. Show a 14 m targeting line for 0.8 s then fire first-hit shot dealing 310. Blocked by minions.
- **Scout** E leaves a visible destructible beacon at origin for 5 s, 1 basic to destroy, 5 m vision obeying walls. Loses bonus reach. Choose Outlook (+2 m vision) or Watch (+4 s duration).
- **Hunter** E targets a visible enemy hero within 7 m and vaults up to 4 m toward them, stopping 2 m away. Lose free aim, reset basic timer. Choose Aim (bonus reach becomes 2 m) or Bolt (next basic within 2 s adds 40).

## 15 / Second trio and skill tree UI

**LOCK** All three additional heroes below are required for V1. Individual test builds can disable unfinished kits. W uses 14 and 38. Each must pass 26 and 41 as applicable.

### Sable / zone mage

Q, 6 s, detonates a marked strip 8 × 1.6 m after 0.55 s for 165. W, 12 s, negate and gain 90 shield for 2 s on success. E, 11 s, place glyph within 7 m, radius 2.5 m, 3 s duration, applies 30% slow while inside. R, 60 s, 0.9 s warning, radius 4 m within 9 m, 260 and 0.6 s stun.

Scribe replaces E with a 3 m wall for 1.5 s using Rampart placement rules without damage. Choose Length (+1 m) or Ink (25% slow for 1 s within 1 m when it falls). Spark replaces E with visible mine, same placement, arms in 0.7 s, triggers on first enemy hero within 2 m for 155 area damage in that radius, expires after 6 s. Choose Fuse (0.4 s arm) or Radius (2.5 m).

### Vex / assassin

Q, 5 s, two 90 damage cuts at ticks 5 and 14 in 90° arc to 2.5 m. Mark first hero hit for 4 s. W, 9 s, perfect block and remove slows on success. E, 9 s, dash up to 6 m to marked enemy in 0.25 s for 100. R, 45 s, within 3 s of E replay the last dash line at 1.5 m width after 0.55 s for 260. Show a disabled reason otherwise.

Shade forces a return to start after 1 s if alive and mobile, E damage 60. Choose Delay (1.6 s) or Cleanse (remove slows on return). Blade consumes mark for +65 E damage, no return. Choose Arc (extra hit splashes in 1.5 m) or Cut (+30 total over three 1 s bleed ticks).

### Mira / independent battle mystic

Q, 5 s, 8 m piercing bolt for 140 to enemies, heal first ally for 45. W, 11 s, block one hit, 70 self-heal on success. E, 12 s, place beacon within 5 m for 4 s, recast to swap once. R, 60 s, 3 m field within 7 m for 3 s. Each second deals 75 to enemies and heals allies 45. No overheal.

Guide changes E recast to an ally's voluntary F within 5 m to teleport to beacon once. Choose Guard (100 arrival shield, 2 s) or Haste (+25% speed, 2 s). Chorus instead consumes beacon on recast for a 110 heal in 3 m. Choose Reach (+1 m) or Echo (55 more after 1 s).

### Choice rules

Present both choices for 15 s without pausing or stealing movement. Use 1 / 2 or click. Confirmation is final. Default first choice on timeout. Server accepts the first valid selection received before the deadline, even during death. Timeout selects the left option at the deadline. Persist by match, seat and tier. Ignore duplicates. Show the confirmed choice on reconnect. Apply before the next new cast when the current cast and recovery end, even if moving or dead. Preserve running cooldown fractions rounded up and charge counts. Do not change a projectile in flight. See enemy branches in Tab and via icon. Use a text label on hover. No irreversible choice outside the match.

## 16 / Interface and player experience

**BUILD** Design the interface around the decision that matters now. G owns interaction, A owns visual production and N supplies confirmed state. Apply hierarchy and redundant cues [S06, S14–S16].

| Surface | Required information | Behavior and edge cases |
|---|---|---|
| Home and party | Region, test hours, ready status, invite, role preferences | Explain unavailable actions. Preserve party after a failed search |
| Select | Role, unique allied picks, four ability previews, paths, lock | Preview changes per path. No monetized slots |
| Top HUD | Game clock, score, gate state and next boss timer | When overtime starts, replace boss timer with ring progress |
| World HUD | Health, shield, rank, branch, major status | Hide off-vision data. Execute line appears only for an applicable effect |
| Bottom HUD | Portrait, HP, QWER, cooldown seconds, E pips, earned gold and next rank | Flash accepted cast once. Predicted costs use a hatch until confirmed |
| Minimap | North-up lanes, wave dots, structures, allies, visible enemies and pit | Right click to navigate with confirmation option. Camp timers obey vision |
| Scoreboard | Hero, role, K/D/A, last hits, rank, paths, ping and mute | Never reveal enemy cooldowns, hidden path or remote cursor |
| Death recap | Last 6 s of incoming hits, block amount, source and time | Show cause, next control window and respawn timer. No hidden-camera replay |
| Results | Winner, finish reason, role metrics, rematch, report | Suppress duplicate result messages by match ID |

At 1920 × 1080 use 16 px minimum body text, 24 px key counters, 48 px targets and a 240 px minimap. Scale UI independently at 85–150%, offer left or right map and compact combat text. At 1280 × 720 stack the talent panel above the ability bar. Keep a clear central 50% for combat.

First session offers a skippable practice lane. Teach movement and three attacks, cast Q at a stationary target, parry a 300 hit with unlimited retries, escape a marked circle with E, then R a 460 HP target with a 240 HP execute line. End with an optional three-camp route. Reset the current step without restarting. A returning player can launch any drill.

## 17 / Art direction and asset production

**LOCK** Original stylized 3D fantasy. Build a continuous three-dimensional lane with modeled ledges, tree canopies, changing elevation, contact shadows and hand-authored materials. Keep the walkable surface legible from the angled camera. Rig Jinwoo so his planted foot, hip rotation and shoulder drive the punch. The flat stand-ins, teaching overlays and exaggerated film effects have no authority over rendering, proportions or finish.

**GATE** Before producing the roster, A delivers a single in-engine lane bend with Jinwoo, one opponent, six minions, a wall and brush. Capture a basic attack, W and R in motion from default zoom at 1080p. Review both team sides, reduced effects and grayscale. Ask five new viewers independently who attacked, what was blocked and where the dragon could hit. Proposed pass is four correct on each question. Save clips, misses and frame times. P signs visual direction and G verifies hit boundaries [S06, S15]. See 28 for the separate six-player performance test.

**BUILD** Environment palette. Keep the human fighter recognizable at top-down scale. **BUILD** Use sunlit gray paving, dark emerald forest, warm forge metal and blue-green river accents. Team identification uses both color and geometry. Amber belongs to neutral actions. Keep the highest contrast on hostile timing and the player's own state.

| Asset set | Slice deliverable | Acceptance at gameplay zoom |
|---|---|---|
| Environment | Straight and curve road, forest wall, brush, ramp, pit, fountain, two team dressing sets | Walkable edge matches path mesh within 0.25 m |
| Structures | Core, gate and rubble states, health feedback | Gate-open lane readable in minimap and grayscale |
| Characters | Six distinct hero models, shared rig where proportions permit, path variants | Identify each from silhouette in a six-unit lineup |
| Creatures | Melee, ranged and ram, three camp silhouettes, Smith | Attack type distinguishable before impact |
| UI and VFX | 24 ability icons, 12 paths, 24 upgrades, status icons, cast previews, hit and objective effects | Text, shape and sound can stand in for team color |

**Technical art contract** [S03]. Metres, Y-up in Unity, local +Z forward, origin at ground between feet. Map coordinate (x,y) maps to Unity (x,0,y). Use one root, humanoid hips, named hand_L, hand_R, foot_L, foot_R, chest and fx_origin sockets. Export FBX or the lead's validated equivalent. Import animation separately. Gameplay root motion off. Keep editable sources out of the shipping bundle.

Prototype budgets per hero: 25k triangles at nearest gameplay zoom, 12k distant, two material slots, one 2K texture set. Aim for 6k triangles per minion or less. Profile the actual worst scene before cutting silhouettes. Use instancing for repeated props and compact textures for terrain. Hide canopy over players, never reveal hidden heroes through fading geometry.

Reuse licensed motion and modular environment content only when the team can document permitted use. Record creator, source, invoice or grant, seat coverage, allowed modification, attribution, AI involvement, review date and build inclusion. Replace unknown assets. Concept art and reference footage confer no third-party asset permissions.

## 18 / Animation, VFX and sound

**BUILD** Start every ability from anticipation, release, contact and recovery. N and G lock the tick markers. A supplies animation, effect and sound cues aligned to them. Render can interpolate. It never decides who was hit. Separate local input feedback from confirmed impact [S05, S06].

| Event | Motion and effect | Audio and substitute cue |
|---|---|---|
| Jinwoo basic | Shoulder twist, alternating fist, compact white impact | Dry contact, small directional spark |
| Q | Four short hand trails, deeper compression before cross | Four rising ticks, bass hit, distinct final shape |
| W | Crossed wrists, frontal arc, ring on successful guard, lit fists during buff | Metal snap only on success. Show blocked amount and remaining buff |
| E | Crouch, directional afterimage, clean stop | Short air cut. Charge pip returns silently |
| R | One airborne spin and extended leg. Dragon emerges from foot, travels nose first | Rising rumble, launch crack, distinct execute sound on confirmed death |
| Smith | Windup line, locked segment, return chevrons and cracked seal | Warning, strike and separate capture chime with caption |
| Structure | Gate pieces fall away from lane. Core death clears hostile effects | Short collapse and end-of-game cue matching result |

Every hero needs idle, locomotion blend, turn, basic variations, QWER states, hurt, stun, death, recall, revive and victory. Include interruption transitions and both talent variants. A skill can change silhouette without changing hit timing. Never show execution just because a predicted client expected a kill.

Telegraph width matches server collision width. Distinguish the solid damage footprint from softer decorative trails. Reserve strongest shape and sound for interruptible danger. In a six-person fight suppress incidental particles before cast boundaries. Cap optional shake at 0.1 s and disable by default. No full-screen white hit flash. Mix priorities: own defense, enemy lethal threat, objective, allied action, minion, ambience. Duck ambience 6 dB during a warning and cap simultaneous minion contact sounds at four.

## 19 / Accessibility and player protection

Use [S14–S16] as review checklists, not a claim of certification. Evaluate in a live crowded scene and in the menus.

- All gameplay controls and menus expose remapping, conflict resolution, reset and keyboard navigation. Provide quick cast, hold or toggle modes, adjustable pointer size, camera speed and edge scroll disable. Do not require simultaneous multi-key chords for a core action.
- Ally ring is continuous, rival ring broken with inward markers, neutral ring double. Add configurable palettes and outlines. Validate grayscale, reduced saturation and both left/right map positions.
- Provide separate master, music, SFX, UI and ambience levels. Caption critical warnings with source, direction and count. A player with audio muted can distinguish a locked strike, guard success and base attack.
- Reduced motion disables camera impulses, trails beyond gameplay boundaries and large particles. Screen high-intensity sequences for flash risk before release. Fix hazards in baseline effects, not just an optional setting.
- Text chat and voice are disabled in the slice. Allow four pings per 6 s with visible cooldown, per-player mute and match reports from Tab or Results. Categories: griefing, harassment, cheating, name and other. No automatic ban from report count.
- P reviews reports with match ID, seat, event time and reason. Require a second reviewer for permanent restrictions. Publish conduct, appeal and support routes before inviting strangers. Avoid collecting real names, voice or unrelated desktop information.

**GATE** Ask a new player to rebind W, finish the guard drill without audio, identify the hostile cast without color and report a mock incident with keyboard-only navigation. Record completion, confusion, resolution and build ID.

## 20 / Engine and repository architecture

**BUILD** The selected baseline is in 34. Commit the exact editor patch, target modules and dependency versions to the project. Keep gameplay code isolated from Unity components.

The first proof covers cursor movement, attack cancellation and an aimed bolt, then a remote guard. Compare authoritative replay, prediction, automation and measured CPU under latency. Use one production stack. See 34 for the alternatives considered.

| Proposed repository path | Responsibility | Dependency rule |
|---|---|---|
| /Sim | Tick loop, fixed units, geometry, stats, status, effects, bots | No scene, animation, wall clock or platform API |
| /Content | Hero, path, map, neutral and rules data | Schema-validated, immutable per match |
| /Server | Session, command validation, simulation host, filtered replication | Depends on Sim and Content |
| /Client | Input, prediction, interpolation, camera, HUD, accessibility | Read-only confirmed state plus local prediction |
| /Presentation | Models, audio, effects, animators and UI skins | Consumes events, cannot directly grant damage |
| /Services | Authentication adapter, party, queue, allocation, results, reports | No hot-path calls inside a simulation tick |
| /Tests | Unit, replay, multiplayer, load and accessibility checklists | Pinned fixtures, versioned expectations |
| /Tools /Docs | Import validators, replay inspector, build scripts, decisions | No production secrets or personal data in examples |

First clone must support one documented command each for validation, headless tests, local server, two-client duel, six-client bot match, Windows client and Linux dedicated packages. Proposed aliases: validate, test, server, duel, match6, package-win, package-server. These are implementation requirements, not existing executables. Include a sample settings file, pins, setup time, error recovery and local-only identity stub. Release builds fail if the stub is enabled.

## 21 / Network protocol and fair timing

**BUILD** Server owns movement, visibility, RNG, cooldowns, hits, purchases if ever added, progression and outcome. Client sends intent, never a damage result. Use reliable ordered transport for sessions, choices, roster and outcomes. Use sequenced unreliable datagrams with the previous two inputs repeated for movement and casts. Start with 15 snapshots/s, 30 input sends/s, tick-indexed event IDs and a full baseline every 2 s [S08, S09, S11].

### Minimum wire contract

| Message | Required fields | Handling |
|---|---|---|
| Join | protocol, build, rulesHash, match, joinToken | Bind authenticated account to one seat, validate expiry and region |
| Command | match, seq, clientTick, verb, targetId?, aimXmm, aimYmm | Server derives seat. Sequence strictly increases per connection. Range and state checked |
| Snapshot | tick, baseTick, lastSeq, visibleEntities, objectives, ownCooldowns | Acknowledge input. Missing delta base requests full state |
| CombatEvent | tick, castId, eventId, source, target, kind, amount, flags | Deduplicate. Redact hidden sources. Do not infer hits from animation |
| Choice | heroId, nodeId, slot, requestId | Acknowledge or reject with reason, idempotent by seat and slot |
| Finish | match, outcome, reason, tick, resultsVersion | Exactly one authoritative result or void |

**Timing policy for the first test** — validate inputs then schedule the earliest unprocessed server tick. Client timestamps are diagnostic. No retroactive guard backdating in baseline. Predict own locomotion and windup. Reconcile to acknowledged state and replay unacknowledged inputs. Smooth sub-0.5 m error over 100 ms. Snap larger errors and count them. Render remote movement initially 2 snapshots behind, show hostile windup using server release tick and synchronized time. No extrapolated hits.

**GATE** Compare 30, 80 and 140 ms RTT with jitter and loss. If honest remote players systematically lose perfect guards, test longer enemy telegraphs before any bounded compensation experiment. Any new rewind rule requires fairness review, new fixture and an explicit maximum. Never accept a client claim that an attack was blocked.

## 22 / Services, resilience and operations

**BUILD** Start with one region chosen from recruited players' measured latency. Do not assume the founder's location is the best host. Use one service process for party, queue, allocator and persistence at first. Isolate the match process. Use Steam identity tickets with documented server validation [S17–S18]. No platform secrets in clients, agent prompts or logs.

1. Client requests session with platform ticket. Service validates ownership and identity, issues short-lived session. Validate role preferences and party membership. Reject incompatible protocols.
2. Allocator reserves six seats after selection. Launch pinned server build. Wait for readiness up to 30 s. Issue one-use seat tokens expiring in 60 s. On allocation failure unwind reservation and restore queue age.
3. Server emits heartbeat every 5 s. After 15 s missing, investigate and stop new placement. At 30 s without recovery mark match void. Reject late result after final void. Offer party requeue with explanation.
4. At disconnect, preserve avatar and cooldowns. After 5 s issue safe retreat toward the nearest intact friendly structure, then base. Defend with basics only. No autonomous objective claims or skill choices beyond standard timeout defaults.
5. Allow authenticated reclaim of the same seat until match end. Rejoin gets fresh visible baseline, timers, roles and latest accepted sequence. Invalidate the former connection. After 90 s absence flag abandonment for review. If everyone leaves for 30 s void the match. No duplicate payouts.
6. Atomically store result by match ID. Retry delivery with bounded backoff. Keep results screen available from server memory during a transient write outage. Alert and hold queue if results cannot persist for 5 min.

Service protection: enforce input size, sequence, rate, ownership, visibility and cooldown checks. Limit sustained command intake to 60/s per seat with 90 burst capacity. Drop excess, log aggregate and review before enforcement. Never send hidden transforms for client-side hiding. Restrict admin access by role, audit privileged actions and rotate exposed credentials before resuming tests.

## 23 / Data, replay and save contracts

**BUILD** Use stable string IDs in source and dense numeric IDs in a per-build manifest. Durations compile to ticks. A content change emits a new immutable rules hash. Keep old replays tied to the exact build. Log seeds, sorted inputs, periodic checksums and outcomes for same-build reproduction [S08].

### Example records

```json
{
  "rulesVersion": "relay-1.0",
  "tickHz": 30,
  "ability": {
    "id": "jinwoo.w", "cooldownTicks": 300,
    "windowTicks": 6, "halfAngleDeg": 60,
    "maxHits": 1, "stepDamage": 75,
    "bonusBpsPerStep": 1000, "maxBonusBps": 4000,
    "buffTicks": 210
  },
  "command": {
    "match": "demo-01", "seq": 45, "clientTick": 99,
    "verb": "cast.w", "aimXmm": 4500, "aimYmm": 0
  },
  "expected": {
    "acceptedTick": 100, "impactTick": 105,
    "incoming": 300, "blocked": 300,
    "bonusBps": 4000, "expiresExclusive": 315
  }
}
```

### Persistent boundaries

- Account record: platform subject, internal ID, settings version, tutorial state, cosmetic preferences, hero match counts and moderation state. Settings are local first and can migrate by version. No permanent power.
- Match record: ID, region, build, rules hash, seed, six pseudonymous seats, team, role, hero, branches, start/end tick, outcome, void reason, per-seat aggregate and replay pointer. One unique result per ID.
- Replay: initial state, every accepted command, disconnect takeover, server events and state checksum every 30 ticks. Seed deterministic streams separately by system. No unordered collection iteration. Inspector jumps to first divergent tick and identifies differing entity fields.
- Draft retention for test planning: 14 days for identifiable match traces and 30 days for raw operational logs. Restrict reports separately and delete expired data automatically. P must approve jurisdiction-specific notice, access, deletion, retention and appeals before public collection.

## 24 / Integration contracts for the V1 build

The orchestrator may consume these observable contracts irrespective of implementation language. Repository concepts are in 20. Data definitions are in 23. The server owns final outcomes. A renderer, bot or client cannot change authoritative state directly.

| Boundary | Consumes | Produces | Failure visible to the player or tester |
|---|---|---|---|
| Content to simulation | Rules version, roster, map and seed | Immutable start state and content hash | Invalid references or a missing spawn prevent start with a specific error |
| Client to server | Bound seat, input sequence, action and aim | Accepted command tick or rejection with reason | Duplicate input has no second effect. A rejected cast restores predicted UI |
| Simulation to scene | Tick, actor, cast, event ID and visible result | Motion, sound, impact cue and HUD update | Replayed event never repeats damage or effects. Losing sight removes live tracking |
| Session to match | Validated invite, identity, seat and build | Six unique seats and one active connection per seat | Reject mismatched build, stale connection or seventh player |
| Recovery to client | Current filtered baseline, acknowledged inputs and branch state | Correct living or dead state, active effects, charges and pending choice | Reconnect cannot refresh cooldowns or expose hidden heroes |
| Match to results | Match ID, outcome and rules hash | Exactly one durable outcome or void | A duplicate write is harmless. Late success cannot replace a void |
| Simulation to replay | Initial state, ordered accepted commands and versioned inputs | Per-second checksum and first differing tick | A missing build or ruleset is reported as incompatible |

### What counts as a working feature

- Headless evidence covers state and arithmetic. A successful compilation alone demonstrates neither a duel nor a match.
- Duel requires two independently controlled clients on different machines, a dedicated host, visible movement correction, a correctly resolved guard and reproducing the outcome from recorded inputs. A LAN-only run cannot establish wide-area feel.
- Trios requires two consecutive matches with six humans on one build, including a winning push and a rematch with reset choices. Bots are valuable for regression and do not satisfy this condition.
- The first trial requires applicable T01–T24 results. V1 requires the complete suite in 26 and 41 plus human judgments in 17, 19 and 33. Missing results are unknown. A documented failure stays a failure even if another client appeared correct.

### Evidence fields

For a test result the useful fields are feature ID, test ID or named scenario, build, content hash, seed, platform, conditions, expected outcome, observed outcome and artifact location. Distinguish unrun, blocked, failed and passed. This document reports zero executed game tests.

## 25 / Measurement and playtest design

**BUILD** Instrument the smallest event set that can explain a decision. Every event includes schema version, match ID, build, rules hash, server tick, pseudonymous seat where relevant and unique event ID. Keep operational and gameplay data separate.

| Event family | Additional fields | Question |
|---|---|---|
| queue_enter, ready, control, leave | cohort, party size, role preferences, region, elapsed ms, reason | Who never gets to play? |
| wave_kill, camp_start, reset, kill | lane or camp, owner, last hitter, elapsed, HP, gold | Does a route pay for itself? |
| lane_visit, takedown, recall | source role, lane, start, end, forced recall, lost wave | Did a gank achieve anything? |
| cast, guard, hit, execute | cast, ability, impact, predicted tick, accepted tick, blocked, remaining HP | Was the outcome readable and fair? |
| boss_mark, return, claim | actor, lane reward, interruption, time | Can a team trade away the boss? |
| choice, disconnect, finish | path, automatic choice, duration, winner, valid or void | What drove repeat play or abandonment? |

A jungle visit begins on entering either outer road within 4 m of its centerline, excluding the first 12 m from base. Merge re-entry gaps under 8 s. A gank requires a hostile laner within 10 m and an offensive action within 6 s of arrival. Attribute outcomes over the next 20 s. Compare team gold and gate HP before and after. Report correlation, never infer causation from a win split alone.

### First experiments

- Four groups of six play two matched games each. Swap sides, reverse order for half. Test normal boss against return-enabled boss using identical kits. Let groups select the third match. Capture explanations before showing results.
- Alternate farming and early gank starts across comparable jungle players. Record camp times, laner interruptions, abandoned waves and first two rotations. Review if a player can gank both lanes repeatedly without losing camp value.
- Test two experienced players and two newcomers per role across groups. Counterbalance hero and team familiarity. Separate solo entrants and premades. For later reviews split by skill band and experience [S07].
- Internal directional thresholds: 3/4 groups prefer the return version, 7/10 new spectators explain who redirected a strike, 70% of participants identify the opposing path after two games. Small tests guide iteration, not market estimates.

## 26 / Acceptance suite

These are expected results, not executed game tests. Store fixtures under the matching ID. For each run record build, platform, seed, event stream and evidence link. A failure in a mandatory case blocks the corresponding milestone.

| ID | Arrange and act | Required result |
|---|---|---|
| T01 | Generate map, mirror spawn points and probe both roads | Six spawns, six camps, four gates, two cores, nav paths to every objective |
| T02 | Run 100 DPS reference route and a 24 s detour | 28/53/80 s against 28/77/104 s. Gold 240 vs 160 at 80 s |
| T03 | Leash at 7.1 m. Kill another camp at 28 s | First resets without reward. Other returns at 118 s |
| T04 | Guard begins on tick 100. Independently strike at 99,100,105,106 | Fail, success, success, fail. At 60° success, at 61° fail |
| T05 | Hits of 74,75,299,300,900 on separate successful guards | 0/10/30/40/40% bonus. After 210 ticks bonus absent |
| T06 | Two projectiles same tick, duplicate first packet | One absorbed, one damaging, one buff and no repeat event |
| T07 | Play Jinwoo reference ledger | 1300 → 880 → 600 → 460 → 160 → 0, Jinwoo unchanged |
| T08 | R on 1,600 max with 540,539 current, then blocked hit | 240 survives, 239 executes, blocked target unchanged |
| T09 | Stop before basic release, then move after next release | No first hit or timer. Exactly one second attack |
| T10 | E twice 9 ticks apart into wall. Attempt third | No wall crossing. Third rejected. Charges return at 240 and 480 ticks from first |
| T11 | Two heroes guard same boss line, then guard the return | One redirect, one seal, no further bounce or ring |
| T12 | Two seals, cancel F with damage. Simultaneous claims | One winner by stable order, exactly one extra ram |
| T13 | No wave, then escorted hit. Destroy one gate | Gate damage 15% then full. Core becomes vulnerable only after gate |
| T14 | Tied structures at 15:00. Contest at 4.9 s | Reset. Five uncontested seconds wins. Unresolved 16:00 draws |
| T15 | Enter brush then disconnect and reconnect during a choice | Unseen transforms absent. Correct seat restored, one node committed |
| T16 | Restart result delivery and attempt duplicate seat use | One result, one progression write, stale connection refused |
| T17 | Six players cast at pit under 140 ms RTT and 2% loss | No duplicate reward or permanent state disagreement. Export timing trace |
| T18 | Spectate without audio or color at minimum resolution | Recognize enemy windup, branch and objective. No overlapping primary controls |
| T19 | Compare repeated same-build simulation and recorded inputs | Identical checksums every second or report first mismatch |
| T20 | Force instance loss and roll back server build | Void once, explain to party, old clients cannot join wrong build |
| T21 | Pick Iron Fist mid-Q, resend, reconnect before 06:00 | Old Q finishes. Next Q uses Iron Fist. Cooldown preserved. Only its upgrades appear |
| T22 | Send choice on the 02:15 deadline while dead | Left branch once. No extra charges. Next match starts unbranched |
| T23 | Capture level ground at 16:9, 4:3 and 21:9 | Default viewport covers 34 by 23.35 m within 0.05 m. No extra vision |
| T24 | Finish last boss claim at 12:05 plus 29 ticks, repeat at 12:06 | First succeeds. Second expires without reward |

## 27 / Solo feasibility and scope

**Planning hypothesis.** Target 26 weeks. Scope increases materially over the private prototype. Missed gates move the date. A three-hero build cannot be relabeled V1.

| By week | Observable result | Consequence if missing |
|---|---|---|
| 2 | Fresh checkout builds a client and headless server. Two clients move, see one attack and agree on HP. Replay reproduces it. | Six months is unproven. Identify whether engine setup, network or validation consumed the time |
| 6 | Remote Jinwoo duel, all buttons, one rigged 3D fighter, measured 30/80/140 ms RTT and a readable parry | Focus the forecast on a duel. More content cannot repair poor controls |
| 12 | Six seats, two lanes, gates, core, camps and a full match against test bots | Defer public platform work. A map walkthrough alone misses this target |
| 18 | First three heroes, two human matches, boss and skill trees. Steam app setup and first install already tested | Keep access limited and revise dates if needed |
| 22 | Six kits, invite rooms, recovery, practice, reports, Playtest review candidate | Hold content changes outside defects |
| 26 | Approved Playtest build, clean installs, all tests and six-player rematch | Report last demonstrated build. No automatic launch |

### Founder time and money

At 5, 10 or 15 hours per week for 26 weeks, Michael has 130, 260 or 390 hours respectively before interruptions. At 10 hours, if 4 hours go to reviewing generated work and 3 to playtesting, 3 remain for art, debugging and product decisions. This example is a capacity check, not a measured productivity ratio. The prior plan assumed 1,320 gross builder hours excluding Michael. There is no defensible conversion from model hours to developer hours.

**Testing ceiling** $1,000/month. Suggested envelopes: infrastructure and traffic $350, agents and builds $250, asset maintenance and audio $150, monitoring and backups $75, reserve $175. Six months capped at $6,000 for those categories only. Including the separate upfront allowance, the combined illustrative ceiling is $7,000. Never count the same purchase twice. Review commitments at $800. This excludes labor, company expenses, professional services, platform fees and ongoing operations. Never spend automatically. Track idle hours, active match hours and cost per completed game.

At the proposed $250 monthly agent and build allocation, 720 hours in a 30-day month permit $0.35 per elapsed hour across all workers, rounded. Four continuously billable workers would each have about $0.087 per worker-hour before build costs. This is an affordability ceiling, not a provider quote. Measure subscriptions, metered usage, runner time and idle costs separately. The whole $1,000 envelope includes infrastructure. Use actual two-week spend times 30/14 as a rough monthly projection, separating one-time purchases. A plan with unused time may still hit usage limits.

**Early investment decision.** Compare the first two weeks with actual founder availability. Record human hours, elapsed time, spend and whether a second person could install and play unaided. If the demo requires continual editor fixes or cannot reproduce a hit, an additional subscription has no demonstrated return. If the build works and capacity limits alone delay independently testable work, extra compute is worth pricing.

## 28 / Steam and live release gates

Steam Playtest is the default external validation path. Use the associated separate app and admit controlled batches [S19]. Early Access is a public product that must justify its present state [S20]. Confirm current platform terms, review requirements, content disclosures and distribution rights before submitting [S21–S22].

### Future commercial Early Access checklist only. V1 uses 40.

| Gate | Evidence for a public release | If missing |
|---|---|---|
| Product | One complete ruleset, at least six readable heroes, complete tutorial and settings | Remain in Playtest |
| Return | Two cohorts of 100 first-time players. At least 30 per cohort complete a session on days 6–8 | Inspect cohorts and interview non-returners |
| Quality | At least 190 valid results per 200 starts and 990 crash-free sessions per 1,000 client sessions | Fix highest failure source, repeat |
| Queue | At least 200 entries across two windows. p90 queue to control ≤120 s. Count abandons separately and as failures | Consolidate windows. Do not add ranked |
| Performance | 240 synthetic clients across 40 matches for 1 h, p95 server step <25 ms and p99 <33.3 ms on recorded hardware | Measure and right-size before promising capacity |
| Client | Provisional Windows 11, 4-core CPU, 16 GB RAM, GTX 1060 6 GB class, SSD. At 1080p low, p95 frame ≤16.7 ms in six-hero pit | Test actual hardware, publish measured requirements |
| Operations | No critical defects. Restore drill, on-call primary and backup, moderation route, costed 90-day operating reserve | Keep sessions private or scheduled |
| Store | Reviewed page, clean install from Steam, rights audit, current AI survey, actual region and hours stated | Block public release |

Queue model: 120 concurrent / 15 min = 8 arrivals per minute, so collecting six from empty takes about 45 s under uniform independent arrivals. That is neither a p90 nor a fairness guarantee. First rehearsal target 300 confirmations × 40% show rate = 120 concurrent only if arrivals synchronize. Scale rehearsals to what recruitment supports.

Release incident policy: stop admissions on result corruption, widespread desync, unauthorized data exposure or a reproducible crash loop. Preserve logs, notify affected users, pin last good build, restore a compatible content version and run a private six-seat smoke before reopening. P owns communications, N owns restoration. Document causes and follow-up tests within two working days.

## 29 / Decisions still requiring evidence

The vision is agreed. The following production choices have defaults so builders can start. They are not represented as founder-approved mechanics.

| Decision | Start with | Decision owner and evidence |
|---|---|---|
| Economy | Auto ranks every 400 gold. No shop | P / G after two playtests. Test a tiny shop only if farm lacks agency |
| Carry identity | Independent ranged lane with team-fight reach | G after role swaps. If it plays like a second solo, test different lane cover before adding stats |
| Jungle freedom | 90 s respawn after death | G after ten matched routes. Measure gank frequency and camp loss together |
| Boss | Two parries then channel for one ram | G after four groups. Reduce reward if skipping never wins a trade |
| Kit balance | All six heroes and their legal branches | G / A after mixed-skill duels and 3v3 |
| V1 roster | All six heroes required | P evaluates further expansion after measured play |
| Engine | Unity 6.3 LTS, URP and C# | Confirm proof in 34. Any change requires an explicit new decision |
| Region / service | Scheduled invite rooms in one region | Evaluate real demand before adding public matchmaking |
| Accounts and obligations | Private repository and least-privilege access | P owns contributor terms, publishing rights, organizational choice and appropriate review before relying on work |
| Commercial model | Equal free combat access. No store in the slice | P decides after engagement and cost review |

### Risks to keep visible in the weekly review

1. A protection jungler becomes mandatory. Compare pick diversity, defensive saves and clear speed across paths. Keep protection tied to a tradeoff.
2. Two solo lanes collapse into four-player group fighting. Measure first unforced rotation and wave losses. Adjust travel, rewards and vision before adding systems.
3. The execute looks unfair. Show both threshold and source of the final damage. Preserve exactly-at-threshold survival in tests.
4. A good clip conceals poor retention. Review completed repeat matches with friends and solo return separately.
5. One founder cannot guarantee continuous coverage. Assign on-call coverage, defer expansion beyond six and stay in controlled testing before overcommitting.

## 30 / Industry research and application

Sources reviewed 21 December 2026. These are role references, first-party engineering articles, accessibility guidance and platform documentation. They do not certify this game, predict demand or specify its cooldowns. Recheck live platform terms at submission. Each label below opens the underlying reference.

- [S01 / ScreenSkills · Games careers](https://www.screenskills.com/job-profiles/browse/games/) — Separate disciplines even when owners overlap.
- [S02 / ScreenSkills · Level design](https://www.screenskills.com/job-profiles/browse/games/design/level-designer/) — Hand off route intent with measurable traversal tests.
- [S03 / ScreenSkills · Technical art](https://www.screenskills.com/job-profiles/browse/games/technical-art/technical-artist/) — Bridge art and engineering through import and profiling checks.
- [S04 / ScreenSkills · UX design](https://www.screenskills.com/job-profiles/browse/games/design/user-experience-ux-designer/) — Prototype feedback and navigation before final skins.
- [S05 / ScreenSkills · Sound design](https://www.screenskills.com/job-profiles/browse/games/audio/sound-designer-games/) — Define trigger, priority and playback context for every cue.
- [S06 / Riot · Clarity in League](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/) — Match shapes to danger and preserve hierarchy in crowded fights.
- [S07 / Riot · Champion balance framework](https://www.leagueoflegends.com/en-us/news/dev/dev-champion-balance-framework/) — Compare different player populations before acting on averages.
- [S08 / Riot · Determinism in League of Legends](https://www.riotgames.com/en/news/determinism-league-legends-introduction) — Save the initial state and inputs and detect divergence.
- [S09 / Riot · Visibility and fog of war](https://www.riotgames.com/en/news/demolishing-wallhacks-valorants-fog-war) — Filter concealed state on the server and test visibility transitions.
- [S10 / Riot · The technology behind Swarm](https://www.riotgames.com/en/news/the-tech-behind-swarm) — Profile path planning separately from per-unit movement.
- [S11 / Unity · Netcode packages](https://docs.unity.com/en-us/multiplayer/netcode/netcode) — Evaluate prediction and authority against the actual duel.
- [S12 / Unity · LTS support](https://unity.com/releases/unity-6/support) — Pin a supported release after the technical spike.
- [S13 / Unity · Test modes](https://docs.unity.cn/Packages/com.unity.test-framework%401.3/manual/edit-mode-vs-play-mode-tests.html) — Separate fast rule checks from runtime scene tests.
- [S14 / Microsoft · XAG 107 input](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/107/) — Review remapping and input alternatives.
- [S15 / Microsoft · XAG 103 sensory cues](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) — Offer more than one channel for important cues.
- [S16 / Microsoft · XAG 118 photosensitivity](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/118) — Check effects for potentially harmful flashes.
- [S17 / Valve · User authentication](https://partner.steamgames.com/doc/features/auth) — Bind authenticated identity to a seat.
- [S18 / Valve · Game servers](https://partner.steamgames.com/doc/features/multiplayer/game_servers) — Plan server hosting and lifecycle explicitly.
- [S19 / Valve · Steam Playtest](https://partner.steamgames.com/doc/features/playtest) — Control access separately from the public product.
- [S20 / Valve · Early Access](https://partner.steamgames.com/doc/store/earlyaccess) — Describe the playable state and avoid promised outcomes.
- [S21 / Valve · Content survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) — Review the live survey for content and AI disclosure requirements.
- [S22 / Valve · Review process](https://partner.steamgames.com/doc/store/review_process) — Test the actual Steam install and leave review time.
- [S23 / GitHub · Reviewing agent output](https://docs.github.com/en/copilot/how-tos/copilot-on-github/use-copilot-agents/review-copilot-output) — Keep generated changes subject to human review.
- [S24 / Adobe · PDF attachments](https://helpx.adobe.com/acrobat/desktop/edit-documents/use-links-and-attachments/add-attachment.html) — Make videos portable as embedded attachments with a static fallback.

## 31 / Handoff and revision control

### Demonstration manifest

| Artifact | What to inspect | Governing sections |
|---|---|---|
| Crossroads_3v3.mp4 · 54 s | 00:00 two lanes, 00:10 fork, 00:27 payoff, 00:32 role paths, 00:37 boss, 00:48 siege | 06–10 |
| Jin_Dragon_Kick.mp4 · 23.5 s | 00:00 basics, 00:04 Q, 00:07 W, 00:12 E, 00:17 R, 00:21 execute | 11–13, 18 |
| Project_Relay_v1.1.md | Plain-text source of truth for humans and coding tools | All sections |
| Project_Relay_v1.1.pdf | Visual review pages, complete spec, source links and bundled files | All sections |

For historical footage only, use the PDF attachment panel to save the videos locally in a compatible reader [S24]. If the viewer hides attachments, the storyboards show key beats. Neither video is a playable build, a benchmark or final-quality character animation. The abandoned map variants and former bell fighter are historical exploration only.

### Edition boundary

Historical references only. This file is authoritative for all six heroes and Steam Playtest. It sets product interfaces without prescribing the founder’s automation workflow.

### Capability references for estimating solo feasibility

- [Claude Code scheduled tasks](https://code.claude.com/docs/en/routines) describes background execution. Cloud scheduling alone establishes no graphics or Unity capability.
- [Claude plan limits](https://support.claude.com/en/articles/11145838-use-claude-code-with-your-pro-max-or-ultra-plan) and [authentication guidance](https://code.claude.com/docs/en/legal-and-compliance) distinguish subscription capacity from supported programmatic access.
- [Unity command line](https://docs.unity3d.com/6000.0/Documentation/Manual/EditorCommandLineArguments.html) supports automated editor execution. Confirm the exact pinned version, licensed editor, target modules and a graphics-capable Windows environment for visual checks.
- [Anthropic parallel compiler experiment](https://www.anthropic.com/engineering/building-c-compiler) illustrates large-scale generation with objective checks. Its throughput and cost cannot predict a multiplayer game's schedule.

## 32 / Integration defaults and edge rulings

Use these BUILD defaults when two systems meet. A named ability overrides a shared default. In a conflict between implementation and a LOCK, stop that change and escalate to P. No other hero inherits Jinwoo's stored damage.

- **Clock and placement.** Assign each hero to exactly one starting seat, movable after countdown. Make every camp targetable at 00:10. Provide a direct 5 m wide path from fountain to the camp 1 and 3 clearings in addition to 06, so even a 5 m/s hero can arrive on time. A 5 s camp transition in the reference includes target acquisition. Track actual first impact, not just walking time.
- **Lane navigation.** Advance on the lane centerline until the next intact enemy structure. Split equally around allied gates using a 2.75 m offset. Minion radius 0.35 m. A wall blocks sight and projectiles. Brush alone does not stop projectiles. Pings for objectives are independent of sight. Mark the entire boss attack line globally while active, without sending hidden actor positions.
- **Target intent.** W uses the world vector from caster to cursor at acceptance. For the boss, defensive facing snaps to the boss but return aim remains the submitted vector. Zero-length aim falls back to last valid facing. F prioritizes an active boss claim over an allied beacon. Reject unavailable actions without consuming a cooldown. Ignore repeat button events until key-up except auto attack and held channel.
- **Rounding.** Positions round to nearest mm with ties away from zero. Fractions of gold always round down, then distribute remainder as specified. Time in raw ticks overrides display. Damage and healing use integer floors once at application. Five seconds is 150 ticks. A 0.65 s cast takes 20 ticks. Interactions exactly on the expiry tick occur after expiry.
- **Camp parity.** Derive monster-only coefficients from measured baseline rotation tests, initially 1.0 unless specified. Normal attacks remain effective for every hero. Utility builds receive no bonus gold. Minions and boss never trigger passive class power except explicit parry credit.
- **Bots.** Training target stands still, casts the recorded attack on command and resets HP per drill. Test bots use only visible state. Every 6 ticks, a lane bot last-hits if safe, retreats below 30% HP and otherwise escorts its wave. Jungle bot clears 1, 2, 3, approaches nearest threatened lane, then contests a live boss. Use deterministic seat order. No bot occupancy is counted as human demand.
- **Save boundaries.** Role and hero use count only on a valid match end. A void retains diagnostic data only. Prevent duplicate tutorial rewards even on retry. No economic value attaches to accounts or test outcomes.

## 33 / Design review and evidence still needed

### What this review established

The 24 production links in 30 were checked for availability and subject. The remaining implementation references were opened separately. Historical links in 43 were carried forward without a full availability audit. The references inform methods. Relay's hero values, technical budgets, release targets and test thresholds are team proposals. No outside studio has endorsed them.

| Review area | Method and decision | Evidence required before scaling |
|---|---|---|
| Combat readability [S06, S15] | Make the damaging edge visible even when the dragon overlaps terrain. Preview its width with the same geometry used for hits. | A and G capture misses and hits from both sides. Compare 17 and T18. |
| Balance [S07] | Split new and practiced players. A winning branch may simply attract more experienced players. | G records pick rate, opponent, side, outcome and sample size. Swap sides and players before adjusting damage. |
| Fair timing [S08, S11] | Simulate guard on the server. The 30 Hz choice remains provisional. | N compares predicted and accepted outcomes under delay and replays T04, T06 and T17. |
| Skill tree [S04, S14] | Check comprehension while players are busy moving. | G observes five first-time players. At least four should describe the change to Q, select unaided and keep moving. Repeat after revisions. |
| Release [S19, S20] | Use a limited test to measure repeat play. A roadmap cannot substitute for a playable build. | P records the decision against 28 with cohort sizes and actual service costs. |

### Desk checks completed for this edition

The route arithmetic gives a 24 s delay and a temporary 80 gold gap. Jinwoo's five Q hits total 420 before branching, 380 with Asura and 370 with Iron Fist. Three empowered punches reduce 880 HP to 460. The dragon leaves 160 before execution. Exactly 240 survives on a 1,600 HP target. Six server steps at 30 Hz last 200 ms.

### Scope of approval

The specification is ready for ticket creation and prototype development. Before committing to production, Michael must be able to demonstrate an in-engine 3D scene, a remote duel and a complete six-person match. Record build ID, test conditions, observed result, owner and next decision for every failure. All 24 baseline cases and 20 additional cases are pending.

## 34 / Engine decision and executable boundaries

**Decision.** Use the Unity 6.3 LTS line, Universal Render Pipeline, C# and the new Input System. The Windows player renders GameObjects with Animator and a screen-space HUD. Use a Linux Dedicated Server player for matches. Keep simulation portable, with no UnityEngine import. A small ASP.NET Core service on .NET 10 LTS handles rooms, Steam verification, allocation and durable results. Use SQLite on a persistent local disk with a single service writer for the initial region. Host one match per process. Treat the service, simulation and visual scene as separate failure domains.

### Why this stack for Relay

| Candidate | Relevant evidence | Tradeoff and conclusion |
|---|---|---|
| Unity | [Stunlock / V Rising](https://unity.com/resources/stunlock-studios-v-rising) demonstrates a demanding multiplayer game using DOTS and HDRP. [Sandbox Interactive / Albion](https://unity.com/blog/albion-online-cross-platform-pvp-mmo-architecture) describes a shipped PvP architecture. [Render pipeline overview](https://docs.unity3d.com/6000.0/Documentation/Manual/render-pipelines.html) explains URP's scalable rendering | Six competitors, compact lanes and a fixed camera favor an inexpensive rendering baseline and a shared C# rules library. These case studies establish feasibility. They did not benchmark Relay or validate this exact combination |
| Unreal | [Gameplay Ability System](https://dev.epicgames.com/documentation/en-us/unreal-engine/gameplay-ability-system-for-unreal-engine) provides a rich ability framework. Epic's [dedicated server tutorial](https://dev.epicgames.com/documentation/en-us/unreal-engine/setting-up-dedicated-servers-in-unreal-engine) assumes a source build and a C++ project | Strong option for an experienced GAS team. Extra native build and integration surface for this solo C# plan. Retain as an alternative only if an actual technical blocker survives a measured comparison |
| Godot | [Dedicated export](https://docs.godotengine.org/en/stable/tutorials/export/exporting_for_dedicated_servers.html), [C#](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html) and [multiplayer](https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html) support this class of project | Credible open-source alternative. Unity-targeted store scenes, materials and animation controllers would require additional conversion and testing |

**Networking decision.** Use a thin adapter over Valve [ISteamNetworkingSockets](https://partner.steamgames.com/doc/api/ISteamNetworkingSockets), via [Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET) as the initial third-party binding. Direct UDP to a dedicated Linux host via CreateListenSocketIP / ConnectByIPAddress. A room code resolves through HTTPS. The player never hosts the match. Match identity and transport authentication are separate checks. Validate native bindings, authenticated encrypted channel, endpoint identity and Steam callbacks on the actual two target platforms before live traffic. No unauthenticated fallback on internet builds. [Steam Datagram Relay](https://partner.steamgames.com/doc/features/multiplayer/steamdatagramrelay) is a future deployment option subject to setup and eligibility. Direct hosting exposes the server endpoint.

Keep the existing sim in charge of movement prediction and reconciliation. [GameObjects anticipation](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.4/manual/advanced-topics/client-anticipation.html) lacks the complete replay loop in the cited version. [Entities prediction](https://docs.unity3d.com/Packages/com.unity.netcode@1.5/manual/prediction.html) is a real alternative but would introduce ECS requirements. Do not stack multiple replication systems. Local tests may use a deterministic in-memory channel with delay and loss. A local stub must be excluded from Playtest builds.

### Project shape

- Repository paths in 20 are logical. Actual Unity root is Game/. Put Sim and Content runtime in Game/Packages/com.relay.core with separate assembly definitions. Client, Server, Presentation and platform adapters live under Game/Assets/Relay. Keep Services, Tools and Tests at root. Prevent a reverse dependency from core to scenes, Steam, networking or storage.
- Use integer millimetres and integer arithmetic with 64-bit intermediates. Fixed normalized aim and angle tables carry content versions. Use stable IDs to break spatial ties. Serialize fields in defined order. No presentation random state in checksums. Keep the client-side predicted subset limited to own motion, aim and pending visual cues.
- Scenes are Boot, Home, Practice and Crossroads. Boot loads platform services once. Practice uses the same Sim with a local host. Crossroads binds baked terrain, actors and HUD to state. A server build excludes cameras, audio, UI and high-resolution assets. Authoritative collision comes from baked data. One manifest per release contains build ID, protocol, content hash, map hash and asset revision.
- Record exact installed 6000.3 patch, editor modules, render pipeline, [input](https://docs.unity3d.com/6000.0/Documentation/Manual/com.unity.inputsystem.html), test framework, wrapper, matching native Steamworks SDK and server binaries. Commit ProjectVersion.txt, Packages/manifest.json, packages-lock.json, asset metadata and service dependency locks. Package versions remain unverified until a clean build. Never assume the latest package works with the editor.
- [Unity support](https://unity.com/releases/unity-6/support) and [editor terms](https://unity.com/legal/editor-terms-of-service/software) govern release support and plan eligibility. Identify the actual contracting party before choosing a license. Do not assume Personal eligibility from the game having zero sales. Verify build-machine entitlement separately.
- [Dedicated server build](https://docs.unity3d.com/6000.0/Documentation/Manual/dedicated-server-build.html), [desktop headless distinction](https://docs.unity3d.com/6000.0/Documentation/Manual/desktop-headless-mode.html), [multiplayer play mode](https://docs.unity3d.com/6000.0/Documentation/Manual/com.unity.multiplayer.playmode.html), [.NET lifecycle](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support) and [SQLite provider](https://learn.microsoft.com/en-us/ef/core/providers/sqlite) are implementation references. Editor simulations never substitute for six installed clients.
- Decision reversal requires an observed blocker in reproducible build, server support, legal eligibility, representative rendering cost or network feel. Compare the same duel, same machine and same impairment. A missed art-quality target alone first calls for a lighting, silhouette or animation correction.

## 35 / Asset sourcing and build-versus-buy plan

**Goal.** A painted, dimensional, elevated battlefield with readable proportions and restrained lighting. A purchased environment supplies modular geometry. Flat low-poly store screenshots do not set the final look. Use consistent bevels, hand-painted value variation, shared foliage shading, grounded feet, bespoke landmark silhouettes and controlled surface contrast. The three hero silhouettes on each side must separate at default zoom.

### Shortlist and spending limits

Budget caps below are internal allocations in USD, inclusive of tax and fees. They are neither live quotes nor purchase instructions. The budget is optional, with a hard aggregate of 1,000. Choose one coherent art family. A pack only qualifies after checking inventory, license, compatibility and a rendered sample.

| Cap | Candidate and intended use | Do not assume |
|---:|---|---|
| 350 | [Synty Fantasy Kingdom](https://syntystore.com/products/polygon-fantasy-kingdom) for masonry, walls, props, gates and road dressing. Test one corner in URP first | Mecanim setup does not include combat animations. Do not import an entire demo scene or accept its default materials as final |
| 150 | [Fantasy Rivals](https://syntystore.com/products/polygon-fantasy-rivals-pack) for compatible monsters, prop silhouettes or a boss proxy. Compare [Fantasy Essentials](https://syntystore.com/products/fantasy-essentials-bundle) as a replacement if contents overlap | Check actual rig, files, stock and render pipeline. No guarantee any pack supplies a finished hero. A bundle replaces allocations, never adds to them |
| 250 | Hero customization and movement gaps after evaluating the free library below. Prioritize Jinwoo's body, gauntlets, hand wraps, boxing stance and a proper kick | Generic motions will need authored contact poses and interruption transitions. A stock character cannot determine Jinwoo's identity |
| 150 | Uncovered audio, effects and UI gaps after free trials. Prioritize distinctive guard, objective and execution cues | Prefer original ground indicators and a modeled dragon head over a generic explosion pack |
| 100 | Compatibility, tax or replacement reserve | Unspent funds stay unused. Substitute the free fallback when a line cannot fit |

### Direct working library

| Need | First source | Integration and fallback |
|---|---|---|
| Rigged adult proxy | [Quaternius Universal Base Characters](https://quaternius.com/packs/universalbasecharacters.html) | Use adult regular and muscular proportions. Check included files in the chosen edition. Define a single humanoid bone map and equipment sockets. Keep original shapes for the six heroes |
| Locomotion, hit reactions, sample attacks | [Universal Animation Library](https://quaternius.com/packs/universalanimationlibrary.html), [Mixamo](https://www.mixamo.com/) and [Adobe FAQ](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html) | Audition eight-direction locomotion, jab, cross, guard, side step, kick and knockdown. Use the chosen skeleton. Missing or poor clips get original Blender poses. Verify the exact clip grant before distribution |
| Stone modules and vegetation | [Modular Dungeon](https://quaternius.com/packs/medievaldungeon.html), [Kenney Nature Kit](https://kenney.nl/assets/nature-kit) | Free proxy route. Rebuild stone edges, tree canopy and gate landmarks in one shading style. Keep silhouettes within baked collision limits |
| Texture and light references | [Poly Haven](https://polyhaven.com/license) | Use permitted asset files. Derive subdued tiling surfaces. Avoid raw high-frequency rock textures behind characters |
| Ability icons, typography | [Game-icons](https://game-icons.net/), [Inter](https://github.com/rsms/inter) | Track each creator, exact terms and required notices. Prefer unique final icon art. Preserve font license. Use distinct shapes for every changed ability |
| Audio | [Sonniss GameAudioGDC](https://sonniss.com/gameaudiogdc), [Kenney collection](https://kenney.itch.io/kenney-game-assets) | Source cloth, footsteps, rock and metal. Layer original transients for combat. Trim silence and compare loudness. Sonniss prohibits AI training. Keep raw audio out of any training corpus |
| Effects | [Unity particle systems](https://docs.unity3d.com/6000.0/Documentation/Manual/ParticleSystems.html) | Shared mesh trails, authored ring shader, particle bursts and animated dragon mesh. Avoid dependency on a proprietary effect for a gameplay warning |

### Asset intake and rights

For every external asset record ID, author, source URL, edition and vendor, acquisition date, invoice or license text, applicable seats and entities, redistribution and modification terms, attribution, AI restrictions, source checksum, import preset, runtime references and fallback. Keep restricted source archives outside distributable builds and public repositories. Preserve required notices. Commercial storefronts may impose different terms for the same pack.

Check the [Synty one-time license](https://syntystore.com/pages/one-time-purchase-licence) separately from [subscription terms](https://syntystore.com/pages/standard-subscription-licence) and the [Unity Asset Store FAQ](https://assetstore.unity.com/browse/eula-faq). The cited Synty one-time terms include limits concerning generative AI datasets, model generation and promotion. This project does not assume a blanket right to send licensed source files to cloud models. Use original interface names and neutral proxies for code generation. Keep vendor files local to entitled environments and out of prompts, training data and generated-mesh inputs. Check any uncertain use before acquisition. A missing grant blocks that asset only. Continue with a primitive or original replacement.

A qualifying sample has no missing materials, pink shaders, broken bones, unlicensed dependencies or vendor demo scripts. Inspect at default zoom, both team colors, grayscale, low graphics and a packed pit. Archive frame cost, memory and art review. A paid kit is a cost-saving option only if its cleanup effort is lower than building the tested lane module.

## 36 / Motion and visual production brief

Reference [Riot character animation](https://www.riotgames.com/en/artedu/character-animation), S06 and [Unity humanoid retargeting](https://docs.unity3d.com/6000.0/Documentation/Manual/Retargeting.html). Aim for readable action poses, short anticipation, explosive contact and distinct recovery. Use 3D keyframes and edited motion capture. The view from the gameplay camera governs approval. Effects reinforce, never obscure, the playable timing. No third-party character likeness, proprietary model, extracted animation or copied map is required.

| Hero | Shape and weight | Motion and opponent cues |
|---|---|---|
| Jinwoo | Wide shoulders, black swept hair, crimson cloth, exposed wraps and oversized metal fists | Hip-led cross, planted lead foot, crossed forearms. Slashing trails for speed, compressed single fist for force |
| Braum | Broad low stance, square shield and stone shoulder | Body leads charge. Rescue points the shield toward an ally. Ground seam predicts wall endpoints |
| Kite | Lean archer, asymmetrical short cape and tall recurved bow | Vault folds legs under body. Thread is a thin piercing streak. Rail line persists for its full windup |
| Sable | Tall triangular mantle, floating broken prism | Hands separate along the marked strip. Glyph, mine and wall use distinct outlines. Ultimate circle tightens before stun |
| Vex | Low profile, paired short blades and split scarf | Two cuts have separate beats. Mark is a split diamond. Return path has chevrons pointing back to origin |
| Mira | Ring staff, upright posture and orbiting bronze beads | A planted beacon has a visible expiry ring. Teleport shows a destination and ally prompt. Healing pulses expand outward |

### Production set

Each hero has a ready stance, eight directional locomotion samples or equivalent blends, stop and turn, two basic variations, windup, release and recovery for each active, block success and miss, branch-specific changed ability cues, hit, stun, recall, death, revive and victory. Shared rigs may reuse underlying clips. Required output is six distinct readable performances. Add melee swing, ranged shot, ram impact, each camp's tell, Smith aim, lock, strike, stagger, kneel, capture, gate rubble and core destruction.

Import at metre scale with a validated Humanoid avatar for bipeds. Use generic rigs for monsters and dragon. Bake in-place movement, strip root displacement from gameplay clips, align source forward, preserve feet, attach effects to sockets. Use a sibling visual transform for jump height and squash. Decode cast phase from server start tick even after reconnect. Do not restart a clip on duplicate events. Use interruptible locomotion blends, explicit stun and death priority, short visual recovery blends and no visual-only extension of lockouts.

### Jinwoo reference shot list at 30 simulation steps/s

- Basic contact at +6. Q contacts +5, +14, +23, +32, +48. Show the shoulder reloading before the final cross. Asura changes those beats to +4, +11, +18, +25, +37. Iron Fist shows one planted windup and contact at +20 or +11 for Reversal.
- W starts immediately. Draw the eligible arc during steps 0–5. Trigger contact audio and gauntlet glow only on confirmed absorption. E draws a short fading ribbon across actual traveled distance. An interrupted dash leaves no ghost endpoint.
- R rises at +6, rotates through a full turn to +24, extends the leg and fires from the heel at +27. Land at +36. Return control at +45. The dragon has a modeled head, horns, open jaw, articulated spine and tapering ember trail. Only the leading collision shape deals damage. A blocked hit gets a broken flame cue. An execution gets a distinct confirmed collapse cue.
- At 60 fps the nominal release frame is twice the simulation offset. At other frame rates, interpolate visual time. In a local capture, first visible contact should be within one simulation step of the corresponding authoritative event. Record network presentation delay separately. No hit-stop that changes simulation time.

## 37 / Hero kit builder and stable identifiers

This is a data authoring interface for development. There is no user-facing character editor. Provide a Unity editor inspector with hero selection, base stats, QWER timeline tracks, branch comparison, validation diagnostics and a preview lane. The same compiler runs without the editor. A kit preview is a deterministic simulation using the same definitions as the server. Editing a value updates the range overlay, predicted hit sequence, changed stats and tooltips. Export only valid, versioned definitions. Live matches retain their initial manifest.

### Authoritative roster IDs and basic attack roles

| ID | Recommended seat | Basic | Q / W / E / R display names | Changed key |
|---|---|---|---|---|
| jinwoo | Jungle | Alternating fist | Hundred Fists / Perfect Counter / Phantom Step / Dragon Kick | Q |
| braum | Solo | Shield bash | Sweep / Brace / Shoulder / Rampart | E |
| kite | Carry | Arrow | Thread / Turn / Vault / Rail | E |
| sable | Solo | Prism bolt | Fracture / Ward / Glyph / Eclipse | E |
| vex | Jungle | Blade cut | Twin Cut / Shed / Lunge / Afterimage | E |
| mira | Carry | Staff bolt | Pulse / Mend / Beacon / Resonance | E |

### Compiler input index

Each row binds one hero to section 11 stats and the named kit section. The four cooldowns are in QWER order, in integer ticks. The two children of each branch are ordered left then right. A final ID is hero.branch.upgrade in lowercase ASCII. Branch and upgrade effects are specified in 12–15 and clarified in 38.

```json
[
 {"id":"jinwoo","kit":"12","tree":"13","cd":[210,300,240,1650],"key":"q","branches":[["asura","pursuit","barrage"],["iron_fist","faultline","reversal"]]},
 {"id":"braum","kit":"14","tree":"14","cd":[180,300,360,1650],"key":"e","branches":[["vanguard","impact","rally"],["warden","escort","anchor"]]},
 {"id":"kite","kit":"14","tree":"14","cd":[180,330,300,1500],"key":"e","branches":[["scout","outlook","watch"],["hunter","aim","bolt"]]},
 {"id":"sable","kit":"15","tree":"15","cd":[180,360,330,1800],"key":"e","branches":[["scribe","length","ink"],["spark","fuse","radius"]]},
 {"id":"vex","kit":"15","tree":"15","cd":[150,270,270,1350],"key":"e","branches":[["shade","delay","cleanse"],["blade","arc","cut"]]},
 {"id":"mira","kit":"15","tree":"15","cd":[150,330,360,1800],"key":"e","branches":[["guide","guard","haste"],["chorus","reach","echo"]]}
]
```

### Data contracts and preview

- Hero record contains stable id, UI key, recommended seat, HP, speedMmPerSec, basic, four named ability IDs, two branch IDs, model, avatar and voice or cue set. Basic contains damage, rangeMm, periodTicks, windupTicks, projectileSpeedMmPerSec (zero for contact) and variant list. Derive from 11 using decimal arithmetic and ceiling. No free passive or persistent power.
- Ability record contains id, slot, cooldownTicks, charges, recharge policy, required unlock, permitted control states, target mode, team filter, rangeMm, shape and dimensions, collision mask, ordered phases, recovery, cancel policy, named effects, telegraph and text keys. Each effect includes relative tick, order, type, amount and unit, eligible targets, duration where needed, stack policy, source-credit and guard classification. Use explicit effect types for damage, healing, displacement, dash, block, status, projectile, zone, wall, beacon, reveal, recharge change and threshold execute. No arbitrary runtime scripts in content files.
- Target modes are self, direction, ground point, visible enemy, marked enemy, visible ally and recast. Shapes are disc, segment strip, swept capsule, cone and direct target. Store widths as full widths, angles as total degrees except explicit half-angles. Distances in mm, percentages in basis points where 10000 is 100%. Store origin and direction snapshots where indicated.
- Branch records contain id, parent, slot, explicit replacement or field operations, two children, UI delta and presentation overrides. Resolve base, branch, upgrade in order. Replacement discards inherited effects except named retained fields. Keep the other buttons, cooldown and charges unless explicitly changed. Expand all legal configurations at content build. Six heroes × (one base + two branches + four upgraded states) gives 42 configurations. Invalid sibling mixes and unknown nodes fail compilation.
- For every configuration render a short tooltip with target, timing, damage, cooldown, restriction and changed behavior. Derive numbers from compiled values. Include an enemy-readable silhouette or icon change. A confirmation may occur mid-cast but the active definition is immutable. Disconnect and duplicate selection tests use the saved effective version.
- Compiler rejects duplicate IDs, orphan references, negative cooldowns, missing icons or cues, invalid phase order, inconsistent hit counts, effects after expiry without explicit detached lifetime, mismatched telegraph dimensions, illegal side effects and unknown fields. Error identifies hero, branch, field and expected range. Preview provides stationary, moving, shielding and interrupting targets, wall placement, ally target, rank control, immunity, reset, single-step, damage log and exportable input replay. The 1,600 HP dummy and 300 strike reproduce section 13. No debug controls ship enabled online.

## 38 / Integration rulings and numerical checks

These are BUILD choices made to remove ambiguity. No balance validation is implied. They apply to both sides.

### Shared execution

- One new cast per actor per tick. Sort accepted orders by server arrival tick, seat and increasing input sequence. While locked, only the buffer in 04 applies. W may cancel an unreleased basic. It cannot cancel a committed ability. W can open during ordinary walking. Instant W consumes a cast slot, never grants overlapping perfect windows and cannot restart any cooldown. Start cooldown on acceptance unless an explicit recast applies.
- Each action targets living valid units at impact. Recheck visibility for targeted selection and tracking. A directional projectile can strike an unseen unit without disclosing its position. Equal-time projectiles use 05. A lethal hit sets a dead-pending flag, suppresses further hits and new actions on that victim, and retains already released effects. Buff expiry at tick t precedes all actions at t. Same-tick kill of both cores is a draw.
- Distance tests include equality. Ground areas use target centers. Swept projectiles expand by target radius. The shown width describes the projectile itself. For frontal blocks compare facing to source direction at contact or the negative incoming projectile direction. A damaging enemy basic or direct hit and attached control are one blockable event. Unblockable ground areas include Sable Q and R, Braum R, Mira R and camp Shell slam except its explicit guard exception in 09. Damage to a shield counts as contact. A perfect block suppresses attached effects. Immunity prevents damage and attached control without spending a guard. A successful W on the primary Smith hit also grants the hero-specific success reward. The return wave never grants a reward.
- Positive speed bonuses use the strongest, then strongest slow, then the minimum in 05. Hard movement lock overrides speed floors. Braum's W walking restriction is a cap. Basic timer measures from attack start, canceled pre-release basics reset immediately. If a windup is interrupted after commitment, no cooldown refund. Dashes end on stun, root or wall. No dash can pass through terrain. Displacement cancels channels and active dashes. Forced travel uses nearest legal point. Use clockwise grid tie order in 06.
- Projectiles have one hit per target per release. Shots originate on the caster center for simulation. Offset visible trails to sockets, keeping the impact plane aligned. All windups and absolute hit offsets start at cast acceptance tick 0. A final phase marked through tick N unlocks at N+1. Standard recovery is five ticks. Buffed damage uses release-time snapshot for each separate strike. Buff triggers on absorption tick t and ends exclusively at t+210 for Jinwoo. Fractional damage floors only once.
- A movement command during Q or R updates the destination after recovery. Unless specified, a non-dash attack roots the caster through release only. Stun prevents recast. No movement-driven casting cancellation after ability commitment. Who delivers a killing blow, assists and gold is decided before an end-of-tick rank increase. Rank bonuses apply to the next tick. Max HP increases on rank even while dead. Never revive a dead hero through rank gain.

### Per-hero edge behavior

| Hero | Rulings beyond the kit tables |
|---|---|
| Jinwoo | Starts with two E charges. Recharging one does not reset the second. Pursuit reduces remaining time only on the current charge, never below zero. Barrage narrows all hits, boosts four jabs only. Iron Fist is a blockable strip hitting each target once. Push along aim. Reversal is consumed on empowered cast acceptance. R slides forward from +6 to +24, clamps to wall, and launches along original aim from the new position. R only damages the first enemy hero |
| Braum | Brace applies the reduction from tick 6 through 29 inclusive even after a perfect guard. Shoulder stops on an enemy hero, ignores allies. Vanguard keeps nine travel ticks. Impact replaces stun duration with 23 ticks. Rally includes caster and triggers on unblocked contact. Warden has nine travel ticks to the allied target's start position. Shield only if both living and within 1 m at arrival. Escort applies to the target. Anchor grants Braum his shield only on successful rescue |
| Kite | Thread pierces until terrain or range. Rail is 1 m wide at 20 m/s and stops at the first hostile including a camp. Vault takes eight ticks. Hunter requires more than 2 m separation, follows the initial line and retains base bonus reach. Reset basic timer on arrival. Aim replaces +1 with +2. Bolt adds one 40-damage component to the next hit in that window. Scout beacon has no body collision or gold value, is visible under ordinary sight and clears on death |
| Sable | Q strip starts at caster along aim. E at point uses standard windup. Scribe uses E range and Braum wall thickness. Ink applies to enemies at removal. Spark checks every tick after arming, one blast only. Eclipse center locks on acceptance and pulses once at +27. Ground spells never mark or damage protected structures |
| Vex | Twin Cut locks direction, second strike at +14, recovery ends at +20. Mark only the first unblocked enemy hero hit per Q, nearest then entity ID. One live mark per caster. Lunge requires a visible marked target within 6 m and stops short of terrain. Hit once within 1 m of target on arrival. Shade returns along legal line in eight ticks without damage, cancels if disabled. Blade consumes the mark on hit. Arc splashes 65 to nearby other hostiles. Cut deals 10 at +30, +60 and +90 after hit. R window begins at first dash arrival. Replay from saved origin to saved endpoint once after 17 ticks, fixed ground strip, no second dash or mark requirement |
| Mira | Q ignores caster, passes allies, heals only first allied hero and damages each hostile once. E uses standard windup. One beacon, no unit collision. Cooldown starts at placement. Base recast swaps caster to the beacon and despawns it, no return. Guide permits one voluntary allied F within 5 m of beacon, excluding Mira. First valid ally by tick then ID takes the destination and consumes it. Chorus requires Mira's E recast. Reach changes burst radius to 4 m. Echo checks original center again after 30 ticks. R pulses at +30, +60 and +90 relative to field creation before removal. Ally healing includes self for Chorus and R |

### World rules

- The base disc in 06 is centered on the core. The fountain disc is walkable. Add the two direct approaches in 32 before subtracting walls. Gates block movement at their footprints. Allow paths around them. The core blocks ordinary walking. Use the nearest reachable attack point on its perimeter. Structure attack reach uses distance to the surface, overriding center-to-center range solely for targets that are structures. A melee hero must be able to hit the core.
- Temporary walls must fit inside the mask without touching a structure, spawn or pit center. Reject if a displaced hero has no legal landing or a required lane has no path around the wall. Block movement and projectiles while active. Recompute affected paths on removal. The permanent sight-wall rule applies to temporary walls. Dead-owned temporary walls expire immediately.
- Friendly units cannot steal last hits from one another through proximity. Minions and structures start an attack immediately on acquisition when ready. Use six-tick windup, no attack while changing targets and no projectile retarget. Neutral camps start at full HP and attack after their first listed interval. A camp reset clears aggro and respawns no additional entity. During overtime disable camps and future spawns, maintain hero respawn timers and prevent any structure damage.
- The Smith is immune to basic and direct ability damage. Seals are global. A skipped windup is spent. If the target disappears after lock, fire on the fixed line. Both teams see the locked line but no concealed actor transform. Only one defender can consume the primary wave. Claims are available to either side after the second break. Contesting by proximity alone does not interrupt. Boss expiry wins ties. The next wave means a wave whose spawn tick is strictly later than award tick.
- Reference route check from west fountain to camp 1 is about 43.0 m straight line. A 5 m/s hero needs about 8.6 s before acquisition. The first-to-second straight line is about 17.7 m, or 3.54 s. A path longer than the allowance can invalidate T02 even with correct damage. Measure both teams with collision. The 100 DPS check is a constant-damage fixture. Real attacks have windup and skill damage. Three ordinary waves pay 264 gold versus 240 from camps. Over the next cycle the waves and camps have different periods. Compare actual income at minutes 3, 6 and 10, plus the value of every failed ambush.

### Final interaction defaults

- All W perfect openings last six steps, ±60 degrees against ordinary threats. Each expires on first eligible contact. Braum reduction is independent of a successful opening. Facing locks at activation except for the Smith-specific rule. Missed W starts full cooldown. Basic attacks and standard hero damage can hit hostile lane units and active camps. The Smith and structures follow their explicit exceptions.
- Vex's mark is spent only by Blade or when replaced, expired or its target dies. Shade records the starting point at acceptance, returns after 30 ticks from arrival by default and does not unlock R a second time. Mira’s base recast is an instant relocation to the beacon without crossing the play bounds. Teleport can cross a wall if the destination is valid, dashes cannot. Root disables voluntary teleport, E recast and Guide travel. Recheck occupancy, control and beacon validity before consuming. A displaced destination uses the nearest legal grid center within 1 m, otherwise fail without consuming the beacon.
- Damage to hero shields counts for interruption and assist credit. An attack that lands on a perfect block does not apply an on-hit mark or a slow. A spell whose area appears after windup checks all valid targets at release. Detached effects retain attribution through the source’s death unless they are owned zones. Warden, Guide, healing pulses and rescue buffs never award assist income without the qualifying action in 08.
- The Smith is a shared encounter, with no owner until a channel completes. A valid primary parry on the second seal still emits its return. The line cannot be bounced indefinitely. Structures and projectiles already launched before overtime cannot break the scoreboard tie after overtime begins. Fountain safety remains active. Entering either team's base protection area does not award the capture ring.
- The first point of passive gold arrives at tick 300 and the award repeats every 30 ticks until termination. No gold after terminal state. The 400-gold rank is an automatic power increase. A rank-six player still accrues gold for summaries. Preview and tutorial use rank zero and explicitly unlock R for the execute drill. Gold, tree, charge and cooldown state persist on reconnect and reset on a new match.

## 39 / Steam identity, rooms and live match interface

### Control service

Use HTTPS with platform certificate verification for account and room calls. Use opaque short-lived service sessions. Match sockets carry commands, events and snapshots. The control service owns memberships, admission, assignment and result durability. Only the dedicated match process computes outcomes. Private local tests may substitute deterministic fake identities compiled out of release builds.

| Operation under /v1 | Essential input | Successful response or observable error |
|---|---|---|
| POST /sessions/steam | Playtest ticket, protocol, build, content hash | Session, expiry, internal player ID and region. Deny wrong app, invalid or reused proof, inactive test or incompatible build |
| POST /rooms | Region, request ID | Room ID, expiring invitation code and leader seat. Six seats maximum. No public listing |
| POST /rooms/join | Code and request ID | Current membership, state and revision. Deny expired, full or in-progress room. An invite never replaces platform identity |
| GET /rooms/{id} | Membership, last revision | Team, available seats, ready flags and own-team picks. Reveal enemy picks only after selection lock |
| POST /rooms/{id}/action | Expected revision, request ID and seat, swap, ready, select, leave or rematch payload | New revision or current state on conflict. Validate actor privileges. One request cannot reserve two seats |
| POST /matches/{id}/connect | Bound service session and installed version | Match endpoint, server identity and one-use seat token from 22. Reissue after authenticated reconnect. Refuse wrong account |
| GET /matches/{id}/result | Participant identity | Pending, terminal result or void. One immutable terminal record |
| POST /reports | Match, subject seat, category, event tick and request ID | Receipt. Validate membership and time. No player-facing disclosure of moderation status |

Create a service identity from the verified Steam subject, never from a client-supplied account number. Use GetAuthTicketForWebApi, wait for the response, verify through ISteamUserAuth/AuthenticateUserTicket on the protected service with the configured Playtest AppID and matching identity. Check appropriate entitlement and current admission. Cancel consumed tickets, clear secret buffers and refresh authentication on expiry. Keep publisher keys server-side. See [Valve identity](https://partner.steamgames.com/doc/features/auth). Server-only heartbeat, reservation and result routes require separate trusted service credentials. Do not accept match results from a player.
**Room rules.** Start with six named positions, West and East × Solo, Jungle, Carry. Join the first empty in that order unless choosing another free seat. Occupied swaps need both approvals. Any roster change resets Ready. The leader starts the 20 s check only when full. Decline stays in the room. First valid allied lock wins an attempted duplicate, next player reselects. On timeout auto-pick in ascending seat order, recommended role first then stable roster ID. Enemy mirrors are valid. A late leave during Load cancels the match before rewards. At Results keep the room. All six must opt in again. Use a fresh match ID and reset hero choices, trees, ranks, cooldowns, vision and timers. Allow side swaps before next ready check.

**Storage.** Persist accounts, memberships, reservations, matches, participants, accepted result IDs, reports and replay metadata. Unique keys on platform subject, active seat, player per active match and terminal match ID. On a valid finish, commit terminal result and six participant summaries in one transaction. Retry a lost acknowledgment using the same ID. A conflicting retry raises an incident and never overwrites the first record. Restore tests use a separate database. Back up before schema migration and verify recovery before accepting a new build. Avoid identifiers beyond the notice and retention policy in 23.

**Wire defaults.** Protocol v1 uses explicit version, message type and bounded payload length. Little-endian fixed-width integer fields. Server tick and per-connection sequence are unsigned 32-bit, positions signed 32-bit mm, event identity combines match, tick and event ordinal. Sequence restarts only with a new authenticated connection epoch. Reject unknown enums, impossible lengths and stale epochs before state mutation. Sort redundant commands by sequence, accept each once and acknowledge highest processed sequence. Aim fields in 23 are relative vectors for direction casts, absolute positions for ground and move commands. Reliable ordered state for room and branch transitions. Unreliable sequenced updates for motion. Keep ordinary datagrams within a measured safe payload starting at 1,100 bytes. Use reliable bounded full baselines for join and recovery. A delta references an acknowledged visible baseline. Drop stale deltas and request a new baseline if necessary.

A six-seat dedicated process owns one match. Initial operational target is one active match with room for a second smoke instance, measured on real hardware. Logical region chosen by actual group RTT. Do not advertise concurrent capacity from an estimate. Log build, tick delay, frame times, snapshot sizes, disconnects, correction distances and result retries. Report costs per completed match. Shut down empty instances after durable results or void and preserve diagnostic data only within policy.

## 40 / Distribution and V1 sign-off

**Deliverable.** A real Windows install via a Steam Playtest child app. Use scheduled access by Playtest keys where available, or Valve's limited admission if appropriate. No base-game purchase, public ranked queue or paid access is required. Steam access and room access are separate. Verify current rules against [Playtest](https://partner.steamgames.com/doc/features/playtest), [SteamPipe](https://partner.steamgames.com/doc/sdk/uploading), [review](https://partner.steamgames.com/doc/store/review_process) and S21 before submission.

| Dependency | Ready evidence | If unavailable |
|---|---|---|
| Publishing identity | Authorized Steamworks partner, main app, child Playtest AppID, correct permissions and distribution rights | Continue local and isolated test builds. Record Steam distribution as blocked |
| Client and host | Windows depot, launch executable, required native libraries and prerequisites. Linux dedicated package hosted separately. Matching protocol and content hashes | Block incompatible joins and show update instructions |
| Store material | Required capsule art and icons, truthful description, applicable content survey and AI disclosures, notices, support contact and feedback method | Use captured in-engine art only for gameplay claims. No misleading concept footage |
| Steam build | Private branch installation on a clean PC, child identity, fresh and upgraded clients, verified online and offline behavior | Fix missing files, credentials, wrong AppID or dependencies before expanding access |
| Distribution | Required reviews complete, correct build live on intended branch, Playtest marked Playable and actual non-developer account admitted | A Playtest key alone is insufficient. A submission receipt is not approval |
| Live rehearsal | Six independent Windows clients, Linux authority, successful completion, changed sides and rematch. Forced process loss and rollback tested separately | Close admissions, preserve evidence and retry after repair |

Valve documents Standard Release keys for Playtest. No public signup is required for the key route. Stop signups before switching to Not Playable where required. This does not automatically revoke previously granted keys. Limit access by admission policy when reopening. Platform status does not replace server-side control of active sessions.

**Mandatory V1 acceptance.** All six selectable and usable in every seat, all 24 final tree builds tested, no reproducible blocker or severe integrity issue, no disallowed assets, T01–T24 and X01–X20 evidenced, input and settings usable at both target resolutions, restore and report paths working, test costs within approved limits. A credible multiplayer result requires at least two consecutive valid six-player matches from the Steam build. No scripted bot result counts. Match quality and repeat demand remain separate findings. Section 28 applies to later public Early Access.

**External facts still needed.** Michael supplies the eventual publisher identity, licensed toolchain, vendor grants, real Steam account access, host region, actual deployment configuration, contact details, approved player notice and tester availability. No live key, private address or secret belongs in this file. These are external dependencies, not missing gameplay rules. In-engine acceptance must settle the final art, animation tuning, physical network margins, machine requirements and balance.

## 41 / Additional acceptance cases

These expected results extend section 26. The evidence fields in 24 apply. Manual cases require an actual person or recorded observation. A static document check cannot pass a runtime test.

| ID | Exercise | Pass condition |
|---|---|---|
| X01 | Clean install of pinned editor and dependencies. Build both targets and launch service | Windows loads Boot. Linux headless server runs a match without GPU or client-only dependency. Protocol and content hashes match |
| X02 | Check every shipping model, clip, font, texture, icon and sound | Provenance, permitted use and required attribution present. No missing materials or vendor demos. Upfront total including charges at most $1,000 |
| X03 | Compare Jinwoo contact and release at 30, 60 and 120 rendered fps. View from both sides | Same authoritative hit ticks. Local cue within one step. Four of five viewers meet 17. Identifiable effects in reduced mode |
| X04 | Compile full roster and deliberately malformed records | Six unique heroes, 24 active slots, 12 branches, 24 leaves and 42 total configurations. Duplicate, unknown, missing and invalid-parent cases rejected with field location |
| X05 | Preview every configuration, save and reload, compare generated text and timeline | Exactly one changed key per branch, legal ancestry only, same compiled hash for identical definitions. No unintended change across heroes |
| X06 | Jinwoo base, Asura and Iron Fist against rank-zero target with no modifiers | Q totals 420, 380 and 370. Barrage totals 412. Faultline 335 and pushes 2.5 m. Reversal contact at +11. Pursuit removes 45 ticks at most once |
| X07 | Braum strikes and rescues at range boundaries | Vanguard deals 70, Impact stun 23 ticks, Rally speed 15%. Warden shields ally for 165 with no enemy damage. Anchor adds 100 self shield. Escort speed 20% |
| X08 | Kite shoots through two targets, then vaults on each path | Q deals 145 then 95. Rail stops on minion. Scout Outlook vision 7 m or Watch 9 s. Hunter Aim adds 2 m or Bolt adds 40 once |
| X09 | Sable mine entered before and after arming. Test wall and glyph | Base mine arms at +21 from placement, Fuse +12, Radius 2.5 m. Single detonation. Length makes 4 m wall. Ink slows at removal. R resolves once at +27 |
| X10 | Vex marks multiple enemies, dashes and replays, with and without control | One first mark. Shade deals 60 and returns once unless disabled. Delay waits 48 ticks. Cleanse removes slow. Blade deals 165. Arc splashes 65 or Cut adds 30. R replays saved line once |
| X11 | Mira uses beacon with two allies requesting it and tests pulses | Exactly one arrival. Guard 100 or Haste 25%. Chorus Reach 4 m or Echo adds 55 at +30. Uninterrupted R deals 225 and heals 135 before caps |
| X12 | Test wrong child AppID, bad ticket, stale invite, duplicate seat token and reconnect | Reject invalid access. Legitimate reconnect binds one seat. No leaked credentials. A logged-out user can still use offline practice |
| X13 | Install through Steam on clean non-developer PC, update and roll back | Correct branch and app. New build joins matching server only. Prior compatible build can be restored. Not Playable and closed admissions tested before reopening |
| X14 | Fill six seats, race allied duplicate picks, mirror opponents, decline and time out | No allied duplicates. Enemy picks concealed until lock. Six ready required. Side swap and rematch use clean state |
| X15 | Play two full Steam matches with six people. Include all six heroes in one match and opposing mirrors in another | Two results, twelve participant records, no bot substitution for evidence. All clients agree on result. Record voluntary rematch separately |
| X16 | Attack an exposed core with every hero from the nearest legal point, with and without a wave | All six can connect. Basic damage follows 07. No spell bypass. Verify both sides and no walking through core |
| X17 | Place a temporary wall across a corridor, force expiration and caster death | No trapped hero, orphan wall, unreachable lane or leaked vision. Rejected placements consume nothing |
| X18 | Simulate jitter, loss, out-of-order inputs, lost baseline and reconnect to hidden actor | Recovered state matches authority. No duplicate action or unauthorized transform. Replay identifies first differing tick for injected mismatch |
| X19 | Turn off voice and color cues, remap guard, report mock incident and review expiry | Human can identify danger, use controls, submit once and receive a receipt. Expired test data removed. No sanctions from report count alone |
| X20 | Six-person fight at pit on recorded reference PC and server, run 30 minutes with repeat matches | Target p95 client frame at most 16.7 ms at 1080p low and p99 server step below 33.3 ms. No crash, unbounded process growth or permanent desync. Record hardware, actual percentiles and exclusions |

### Numerical test preconditions

X06–X11 use one rank-zero attacker without buffs, a visible stationary 1,600-HP hostile with no mitigation, no other actors except those specified, no collisions with terrain and all abilities available. Reset cooldowns and HP between alternate branches in the test harness only. Repeated hits within one cast retain live state. T07 uses the film ledger rather than real-time cooldown sequencing. For X16 use a separate match fixture with one enemy gate already down, no rank or buff and then an allied minion within 9 m of the core. Jinwoo deals 15 and 100 respectively. Normal play never exposes those setup controls.

### Coverage beyond hand-picked examples

For each of 42 compiled hero configurations, exercise each of the four buttons in a legal state and at least one invalid state. That gives 336 baseline button checks before additional status interactions. Include cooldown or charge exhaustion, death, stun and valid target boundaries. Run 36 ordered attacker/defender hero pairs for frontal and rear basics. Exercise the 24 final builds at ranks zero and six. Check every hero can receive income and clear each camp with measured elapsed time. Steam human acceptance and synthetic matrix coverage answer different questions.

## 42 / Feature acceptance index for ticket creation

Each row specifies the observable result and tests for a product area. The JSON in 02 supplies prerequisite IDs. These rows describe what a ticket must deliver, without assigning an agent or defining how to schedule it. A ticket can reference a single ID, kit, map feature or named boundary. Retain the relevant section IDs, inputs, visible result, failure case and evidence so a downstream implementer can work from this file alone.

| Feature | Deliverable and failure boundary | Evidence |
|---|---|---|
| sim | Seeded server state, stable command order, deterministic replay | T19 |
| arena | Navigation, team visibility geometry and fixed 3D framing | T01, T23 |
| jinwoo | Hero actions, guard, charge, execute and training target | T04, T05, T06, T07, T08, T09, T10 |
| transport | Remote clients, authoritative commands and filtered snapshots | T19 |
| duel | Playable remote duel and visible hit feedback | Human demonstration in 24 |
| economy | Two lane waves, six camps, shared match clock and victory | T02, T03, T13, T14 |
| trios | Six remote seats and mirrored Jinwoo, Braum and Kite | Human demonstration in 24 |
| smith | Parry, claim and one additional lane ram | T11, T12, T24 |
| sessions | Invite, identity, seat recovery, void and idempotent results | T16, T20 |
| trees | Two in-match choices with reconnect and reset for the first trio | T15, T21, T22 |
| trial | Internal three-hero trial, evidence for the first trio | T17, T18 |
| platform | Versioned client, server, control service and clean build | X01 |
| visual | One approved lane and rig, asset provenance and clip timing | X02, X03 |
| catalog | Validated six-hero definitions and tree compilation | X04, X05 |
| fullroster | Six selectable heroes and all final builds | X06, X07, X08, X09, X10, X11 |
| steam | Child app identity, invite lifecycle and installable beta | X12, X13 |
| v1 | Six humans finish and rematch on Steam with all gates satisfied | X14, X15, X16, X17, X18, X19, X20 |

**Dependency interpretation.** A platform build can be shown without a Steam partner account. Sessions can be shown with isolated test identities. Steam acceptance cannot. The independent catalog is data only. Full roster includes assets, gameplay, HUD, online visibility, bots and all upgrade paths. The internal trial can use the first three heroes. V1 also requires full roster, Steam delivery and integrated results. Tests shared by components are intentionally reused.

**Example decomposition.** For Braum's rescue, the content result is a legal Warden replacement and two child upgrades. The simulation result is a valid allied target, nine-step collision-limited movement and one conditional shield. Presentation shows the allied destination and shield without a hostile damage cue. Networking reconciles interrupted travel. The acceptance evidence combines X04, X05, X07, T15, T19 and a six-player recording. A green data import alone does not demonstrate the feature.

## 43 / Research archive and source boundaries

Sections 30–31 preserve the original production and feasibility references. Sections 34–40 link primary implementation material directly beside decisions. This archive carries forward the earlier competitive landscape, mechanics, distribution and development research for independent exploration. It is historical context. Some links are dynamic, language-specific, access-restricted or may have expired. No live population, license or purchase decision relies on an archived chart. A storefront identifies a game, a forum post describes an experience and a vendor case study illustrates a possible method. None establishes comparative superiority.

### Applying the research

- Compare League dueling and HotS-style in-match choices with 12–15. Study Lost Ark for martial movement and impact pacing. Create original work.
- Use Steam charts for relative activity on that platform only. Never combine concurrent players with monthly active players, downloads or gross revenue. Reassess queue feasibility with actual arrival rates.
- Use historical shutdown and genre experiments to frame retention tests, not to assign a single cause of failure. Community AI projects are exploratory examples. Rely on the runnable build and recorded tests for engineering claims.
- The source list is informational. No executable dependency should be inferred from an external article. No third-party material is licensed by inclusion here.

### Design and character references

- [R019 · heroesofthestorm.blizzard.com / heroes](https://heroesofthestorm.blizzard.com/en-us/heroes)
- [R020 · www.dota2.com / 7.36](https://www.dota2.com/patches/7.36)
- [R021 · www.smite2.com / open beta 12 update notes](https://www.smite2.com/news/open-beta-12-update-notes/)
- [R022 · www.leagueoflegends.com / fiora](https://www.leagueoflegends.com/en-us/champions/fiora/)
- [R023 · www.playlostark.com / breaker breakdown](https://www.playlostark.com/en-us/news/articles/breaker-breakdown)
- [R024 · store.steampowered.com / Battlerite](https://store.steampowered.com/app/504370/Battlerite/)
- [R051 · www.leagueoflegends.com / the return of arena](https://www.leagueoflegends.com/en-us/news/game-updates/the-return-of-arena/)
- [R052 · community.pokemon.com / 22593](https://community.pokemon.com/en-us/discussion/22593)
- [R053 · news.blizzard.com / core concepts battleground basics](https://news.blizzard.com/en-us/article/20720248/core-concepts-battleground-basics)
- [R071 · km.vainglorygame.com / 3v3 meta 4 0](https://km.vainglorygame.com/news/3v3-meta-4-0/)
- [R082 · news.blizzard.com / heroes of the storm update july 8 2022](https://news.blizzard.com/en-gb/article/23820714/heroes-of-the-storm-update-july-8-2022)
- [R108 · www.leagueoflegends.com / how to play](https://www.leagueoflegends.com/en-us/how-to-play/)

### Audience and business context

- [R001 · appmagic.rocks / EN MobileMarkeLandscape2026.pdf](https://appmagic.rocks/files/view/upload/Reports/EN_MobileMarkeLandscape2026.pdf#page=48)
- [R002 · mobilegamer.biz / the top grossing mobile games of 2025](https://mobilegamer.biz/the-top-grossing-mobile-games-of-2025/)
- [R003 · steamcharts.com / Steam app 570](https://steamcharts.com/app/570)
- [R004 · escharts.com / top esports games 2025](https://escharts.com/news/top-esports-games-2025)
- [R005 · newzoo.com / pc console market 2025 full year](https://newzoo.com/articles/pc-console-market-2025-full-year)
- [R006 · cloud.tencent.com / wzry](https://cloud.tencent.com/customer/wzry)
- [R034 · mobilegamer.biz / the top grossing mobile games of 2025](https://mobilegamer.biz/the-top-grossing-mobile-games-of-2025/?pubDate=20260514)
- [R035 · en.moonton.com / 372.html](https://en.moonton.com/news/372.html)
- [R036 · www.prnewswire.com / tencents timi studios sets world daily active user record as mobile moba ho](https://www.prnewswire.com/news-releases/tencents-timi-studios-sets-world-daily-active-user-record-as-mobile-moba-honor-of-kings-hits-100-million-dau-301164359.html)
- [R042 · sensortower.com / 2025 q4 unified top 5 moba units us 6040a6f5241bc16eb8a537f2](https://sensortower.com/blog/2025-q4-unified-top-5-moba-units-us-6040a6f5241bc16eb8a537f2)
- [R043 · sensortower.com / compass stand outs in japan mobile moba](https://sensortower.com/ja/blog/compass-stand-outs-in-japan-mobile-moba)
- [R044 · sensortower.com / honor of kings expands globally with strong launch](https://sensortower.com/blog/honor-of-kings-expands-globally-with-strong-launch)
- [R087 · investgame.net / EN Monetization Report 2025.pdf](https://investgame.net/wp-content/uploads/2025/11/EN_Monetization_Report_2025.pdf#page=16)
- [R088 · newzoo.com / november 2026 pc console rankings](https://newzoo.com/articles/november-2026-pc-console-rankings)
- [R090 · esportsinsider.com / arena of valor defeats honor of kings world championship viewership](https://esportsinsider.com/2025/12/arena-of-valor-defeats-honor-of-kings-world-championship-viewership)
- [R091 · escharts.com / most watched mobile esports games 2025](https://escharts.com/news/most-watched-mobile-esports-games-2025)
- [R124 · mobilegamer.biz / augusts top grossing mobile games honor of kings gossip harbor pubg royal m](https://mobilegamer.biz/augusts-top-grossing-mobile-games-honor-of-kings-gossip-harbor-pubg-royal-match-roblox-more/)
- [R125 · mobilegamer.biz / novembers top grossing mobile game chart roblox monopoly go gossip harbor h](https://mobilegamer.biz/novembers-top-grossing-mobile-game-chart-roblox-monopoly-go-gossip-harbor-honor-of-kings-more/)
- [R126 · newzoo.com / october 2026 pc console rankings](https://newzoo.com/articles/october-2026-pc-console-rankings)

### Historical catalog, distribution and developer examples

- [R007 · steamcharts.com / Steam app 2437170](https://steamcharts.com/app/2437170)
- [R008 · steamcharts.com / Steam app 961200](https://steamcharts.com/app/961200)
- [R009 · steamcharts.com / Steam app 1049590](https://steamcharts.com/app/1049590)
- [R010 · steamcharts.com / Steam app 544610](https://steamcharts.com/app/544610)
- [R011 · steamcharts.com / Steam app 504370](https://steamcharts.com/app/504370)
- [R012 · steamcharts.com / Steam app 1869590](https://steamcharts.com/app/1869590)
- [R013 · steamcharts.com / Steam app 2396910](https://steamcharts.com/app/2396910)
- [R014 · steamcharts.com / Steam app 1283700](https://steamcharts.com/app/1283700)
- [R015 · steamcharts.com / Steam app 204300](https://steamcharts.com/app/204300)
- [R016 · steamcharts.com / Steam app 386360](https://steamcharts.com/app/386360)
- [R017 · steamcharts.com / steamcharts.com](https://steamcharts.com/)
- [R018 · steamcommunity.com / 571524191533139168](https://steamcommunity.com/games/1283700/announcements/detail/571524191533139168)
- [R025 · store.steampowered.com / Punk Dog Wars](https://store.steampowered.com/app/5365310/Punk_Dog_Wars/)
- [R026 · store.steampowered.com / Firefield](https://store.steampowered.com/app/4527100/Firefield/)
- [R027 · partner.steamgames.com / advancedaccess](https://partner.steamgames.com/doc/store/advancedaccess?language=english)
- [R028 · partner.steamgames.com / steamdirect](https://partner.steamgames.com/steamdirect)
- [R029 · partner.steamgames.com / playtest](https://partner.steamgames.com/doc/features/playtest)
- [R030 · partner.steamgames.com / contentsurvey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey)
- [R031 · www.dol.gov / 14a flsa non profits](https://www.dol.gov/agencies/whd/fact-sheets/14a-flsa-non-profits)
- [R032 · docs.github.com / about github copilot](https://docs.github.com/en/copilot/get-started/about-github-copilot)
- [R037 · blog.comfy.org / we built a multiplayer 3d game in](https://blog.comfy.org/p/we-built-a-multiplayer-3d-game-in)
- [R038 · www.reddit.com / lyciusio an opensource multiplayer rts built with](https://www.reddit.com/r/ClaudeGameDev/comments/1yfbykk/lyciusio_an_opensource_multiplayer_rts_built_with/)
- [R039 · store.steampowered.com / Direlands Extraction](https://store.steampowered.com/app/4726670/Direlands_Extraction/?curator_clanid=46593670)
- [R040 · store.steampowered.com / 2385310](https://store.steampowered.com/app/2385310/)
- [R041 · store.steampowered.com / oldnews](https://store.steampowered.com/oldnews/?appgroupname=Heavy+Metal+Machines&appids=331360&enddate=1672560000&feed=steam_community_announcements)
- [R045 · github.com / lycius](https://github.com/fazilaltinel/lycius)
- [R046 · store.steampowered.com / 4726670](https://store.steampowered.com/app/4726670/)
- [R048 · partner.steamgames.com / earlyaccess](https://partner.steamgames.com/doc/store/earlyaccess)
- [R049 · store.steampowered.com / 2144870](https://store.steampowered.com/app/2144870/?l=english)
- [R050 · store.steampowered.com / Touhou Chihaya Battle Festival](https://store.steampowered.com/app/5580470/Touhou_Chihaya_Battle_Festival/)
- [R054 · store.steampowered.com / Bloodline Champions](https://store.steampowered.com/app/6370/Bloodline_Champions/)
- [R055 · store.steampowered.com / Deadlock](https://store.steampowered.com/app/1422450/Deadlock/?curator_clanid=45514146&l=latam)
- [R056 · steamdb.info / charts](https://steamdb.info/app/1422450/charts/?peak=228086)
- [R057 · docs.github.com / searching discussions](https://docs.github.com/en/search-github/searching-on-github/searching-discussions)
- [R058 · store.steampowered.com / 5040240](https://store.steampowered.com/app/5040240)
- [R059 · store.steampowered.com / posts](https://store.steampowered.com/news/posts/?enddate=1645214436&feed=steam_community_announcements)
- [R060 · store.steampowered.com / 3510360](https://store.steampowered.com/app/3510360?l=tchinese)
- [R061 · play.google.com / id=com.rsg.heroesevolved](https://play.google.com/store/apps/details?id=com.rsg.heroesevolved)
- [R062 · play.google.com / hl=en](https://play.google.com/store/apps/details?hl=en&id=com.funcube.loa)
- [R063 · play.google.com / hl=es](https://play.google.com/store/apps/details?hl=es&id=com.funcube.loa)
- [R064 · play.google.com / hl=en](https://play.google.com/store/apps/details?hl=en&id=com.rsg.heroesevolved)
- [R065 · play.google.com / hl=en](https://play.google.com/store/apps/details?hl=en&id=com.rovio.battlebay)
- [R066 · store.steampowered.com / Tribute](https://store.steampowered.com/app/2144870/Tribute/)
- [R067 · store.steampowered.com / Plunder Protocol](https://store.steampowered.com/app/3761960/Plunder_Protocol/?l=finnish)
- [R068 · store.steampowered.com / 1924490](https://store.steampowered.com/app/1924490?curator_clanid=41373171&l=english)
- [R069 · store.steampowered.com / Shape of Dreams](https://store.steampowered.com/app/2444750/Shape_of_Dreams/?curator_clanid=33217084&l=latam)
- [R072 · play.google.com / id=com.netease.g78na.gb](https://play.google.com/store/apps/details?id=com.netease.g78na.gb)
- [R073 · play.google.com / gl=us](https://play.google.com/store/apps/details?gl=us&hl=en&id=com.wolffun.herostrike)
- [R074 · play.google.com / hl=es](https://play.google.com/store/apps/details?hl=es&id=com.ngame.allstar.eu)
- [R075 · play.google.com / hl=lo](https://play.google.com/store/apps/details/Crisis_Action_7th_Anniversary?hl=lo&id=com.herogames.gplay.crisisactionsa)
- [R076 · play.google.com / hl=en US](https://play.google.com/store/apps/details/?hl=en-US&id=com.supercell.brawlstars)
- [R077 · play.google.com / hl=en IN](https://play.google.com/store/apps/editorial?hl=en-IN&id=mc_editorialmd_genshin_impact_fcp)
- [R078 · play.google.com / gl=US](https://play.google.com/store/apps/details?gl=US&hl=en&id=com.ubisoft.might.magic.heroes.fantasy.rpg)
- [R079 · play.google.com / gl=US](https://play.google.com/store/apps/details?gl=US&hl=en&id=com.venan.boh)
- [R080 · steamcommunity.com / 3949154699980095408](https://steamcommunity.com/app/1869590/discussions/0/3949154699980095408/)
- [R081 · steamcommunity.com / 587310457621276965](https://steamcommunity.com/app/504370/discussions/0/587310457621276965/)
- [R083 · store.steampowered.com / Sirocco](https://store.steampowered.com/app/2790090/Sirocco/)
- [R084 · webapps.dol.gov / er16.asp](https://webapps.dol.gov/elaws/whd/flsa/scope/er16.asp)
- [R085 · partner.steamgames.com / review process](https://partner.steamgames.com/doc/store/review_process)
- [R086 · partner.steamgames.com / game servers](https://partner.steamgames.com/doc/features/multiplayer/game_servers?l=english&language=english)
- [R092 · steamcharts.com / Steam app 2790090](https://steamcharts.com/app/2790090)
- [R093 · steamcharts.com / Steam app 1924490](https://steamcharts.com/app/1924490)
- [R094 · steamcharts.com / Steam app 6370](https://steamcharts.com/app/6370)
- [R095 · store.steampowered.com / 4495880](https://store.steampowered.com/app/4495880/)
- [R096 · github.com / SpaceMolt](https://github.com/SpaceMolt/)
- [R097 · steamcommunity.com / announceme](https://steamcommunity.com/groups/steamworks/announceme)
- [R098 · partner.steamgames.com / earlyaccess](https://partner.steamgames.com/doc//store/earlyaccess)
- [R099 · store.steampowered.com / 3DMOBA](https://store.steampowered.com/app/4898000/3DMOBA/)
- [R100 · play.google.com / hl=en AU](https://play.google.com/store/apps/details?hl=en-AU&id=com.bandainamcoent.dbgekishinsquadra)
- [R101 · play.google.com / hl=es US](https://play.google.com/store/apps/details/?hl=es-US&id=com.riotgames.league.wildrift)
- [R102 · play.google.com / gl=ID](https://play.google.com/store/apps/details?gl=ID&id=com.mobile.legends)
- [R103 · play.google.com / hl=es](https://play.google.com/store/apps/details/Pok%C3%A9mon_UNITE?hl=es&id=jp.pokemon.pokemonunite)
- [R105 · store.steampowered.com / 1049590](https://store.steampowered.com/app/1049590/)
- [R106 · store.steampowered.com / Predecessor](https://store.steampowered.com/app/961200/Predecessor/?cc=gb&l=english)
- [R107 · store.steampowered.com / Omega Strikers](https://store.steampowered.com/app/1869590/Omega_Strikers/?beta=1&l=english)
- [R109 · play.google.com / hl=es](https://play.google.com/store/apps/details?hl=es&id=com.finest.heroes5v5)
- [R110 · play.google.com / hl=](https://play.google.com/store/apps/details?hl=&id=com.plarium.mechlegion)
- [R111 · play.google.com / hl=en US](https://play.google.com/store/apps/details/?hl=en-US&id=com.pixonic.wwr)
- [R112 · play.google.com / gsr=SmpqGFllM01MelpGMnZ0ZGxTamwvTHNaa0E9PcICTQohCh1jb20uR2FnZ2xlLmZ1bi5Hb29](https://play.google.com/store/apps/collection/cluster?gsr=SmpqGFllM01MelpGMnZ0ZGxTamwvTHNaa0E9PcICTQohCh1jb20uR2FnZ2xlLmZ1bi5Hb29zZUdvb3NlRHVjaxAHGAgwATgAShwIAhAAGhBHb29zZSBHb29zZSBEdWNrIAAoADAAUABYAWAA%3AS%3AANO1ljLzsGA)
- [R113 · www.reddit.com / realtime competitive multiplayer io game built](https://www.reddit.com/r/ClaudeAI/comments/1t3lisz/realtime_competitive_multiplayer_io_game_built/)
- [R114 · news.ycombinator.com / item](https://news.ycombinator.com/item?id=50642030)
- [R116 · github.com / game playlot](https://github.com/zees-games/game-playlot)
- [R118 · store.steampowered.com / 4955820](https://store.steampowered.com/app/4955820/?curator_clanid=4777282)
- [R119 · docs.unity.com / netcode](https://docs.unity.com/en-us/multiplayer/netcode/netcode)
- [R120 · docs.github.com / code review](https://docs.github.com/en/copilot/concepts/agent-capabilities/agent-powered-workflows-and-operations/code-review)
- [R122 · www.reddit.com / i built a browser multiplayer fps with ai and](https://www.reddit.com/r/ClaudeAI/comments/1x00e19/i_built_a_browser_multiplayer_fps_with_ai_and/)
- [R123 · www.reddit.com / i used claude as a copilot to build stickroyalea](https://www.reddit.com/r/ClaudeAI/comments/1xds1ga/i_used_claude_as_a_copilot_to_build_stickroyalea/)

