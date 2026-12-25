# Ticket index

One line per ticket. Workers do not read this file. They read their own ticket.
States: `todo`, `in flight`, `review`, `merged`, `parked`. Only the orchestrator changes them.

## Phase 1

| Ticket | Name | Lane | Machine | Blocked by | State |
|---|---|---|---|---|---|
| T-001 | Whole-number geometry | parallel | cloud | none | merged |
| T-002 | Random streams and state checksums | parallel | cloud | none | merged |
| T-003 | Safe reading and writing of network bytes | parallel | cloud | none | merged |
| T-004 | World state, commands and events | serial | cloud | T-001, T-002 | merged |
| T-005 | Command intake | parallel | cloud | T-004 | merged |
| T-006 | Moving and bumping | parallel | cloud | T-004 | merged |
| T-007 | The basic attack | parallel | cloud | T-004 | merged |
| T-008 | Network messages, version 1 | parallel | cloud | T-003, T-004 | merged |
| T-009 | Test network with delay and loss | parallel | cloud | none | merged |
| T-010 | The tick loop | serial | cloud | T-005, T-006, T-007 | merged |
| T-011 | Record and verify a match | serial | cloud | T-010 | merged |
| T-012 | A real server and two test clients | serial | cloud | T-008, T-009, T-010, T-011 | merged |
| T-013 | Watch a match in a web page | parallel | cloud | T-011 | merged |
| T-014 | The Unity project | serial | pc | none | merged |
| T-015 | Play the duel in Unity | serial | pc | T-012, T-014 | merged |
| T-016 | Prove Phase 1 | serial | cloud | T-013, T-015 | review |
| T-017 | Close a gap in the local test network | parallel | cloud | T-009 | merged |
| T-018 | Catch missing Unity references in the cloud | parallel | cloud | none | merged |

## Phase 2

| Ticket | Name | Lane | Machine | Blocked by | State |
|---|---|---|---|---|---|
| T-019 | Prove Steam networking on a plain server | parallel | cloud | none | merged |
| T-020 | Finding a way around walls | parallel | cloud | none | merged |
| T-021 | What each team can see | parallel | cloud | none | merged |
| T-022 | The Crossroads map | serial | cloud | T-020 | merged |
| T-023 | World state for abilities | serial | cloud | T-010, T-011 | merged |
| T-024 | Casting, cooldowns and the input buffer | parallel | cloud | T-023 | merged |
| T-025 | Shots that fly and hit | parallel | cloud | T-023 | merged |
| T-026 | Parries, shields and control | parallel | cloud | T-023 | merged |
| T-027 | Jinwoo's full kit | serial | cloud | T-024, T-025, T-026 | merged |
| T-028 | Heroes walk the real map | serial | cloud | T-022, T-027, T-031 | merged |
| T-029 | Send each player only what they may see | serial | cloud | T-012, T-021, T-028, T-032, T-037, T-041 | merged |
| T-030 | Your own hero answers at once | serial | cloud | T-029 | merged |
| T-031 | The shortest real walk | parallel | cloud | T-020, T-022 | merged |
| T-032 | Tell the player why, and carry abilities | serial | cloud | T-008, T-012, T-023 | merged |
| T-033 | Small fixes to the replay page | parallel | cloud | T-013 | merged |
| T-034 | A crashed match still saves a good replay | parallel | cloud | T-011 | merged |
| T-036 | One lost packet never eats a button press | parallel | cloud | T-032 | merged |
| T-037 | Abilities in a real match | serial | cloud | T-027, T-036 | merged |
| T-041 | Real matches are played on the real map | serial | cloud | T-028, T-037 | merged |
| T-046 | Jinwoo walks while he punches | serial | cloud | T-042 | merged |
| T-055 | A click never eats a skill, and punches from brush show you | serial | cloud | T-046 | merged |
| T-047 | The best art we can borrow | parallel | cloud | none | merged |
| T-048 | The animation workshop, proven on Jinwoo's Q | parallel | cloud | none | merged |
| T-057 | Good characters for free | parallel | cloud | none | merged |
| T-058 | A character factory that matches the map | parallel | cloud | none | merged |
| T-049 | The game window keeps up | serial | pc | T-029, T-046 | merged |

## Phase 3

| Ticket | Title | Lane | Machine | Blocked by | State |
|---|---|---|---|---|---|
| T-035 | The match clock, gold and ranks as plain rules | parallel | cloud | none | merged |
| T-038 | The Smith's clock, seals and claim as plain rules | parallel | cloud | none | merged |
| T-039 | Jungle camps as plain rules | parallel | cloud | none | merged |
| T-040 | Lane minions and towers as plain rules | parallel | cloud | none | merged |
| T-044 | What a test bot decides | parallel | cloud | none | merged |
| T-042 | Shots that follow their target | serial | cloud | T-041 | merged |
| T-045 | The map is ready for falling gates and minions | serial | cloud | T-041, T-042 | merged |
| T-050 | Minions, towers and camps exist in a match | serial | cloud | T-045, T-046, T-055 | merged |
| T-051 | The lanes come alive | parallel | cloud | T-050 | merged |
| T-052 | The jungle comes alive | parallel | cloud | T-050 | merged |
| T-053 | Gold, ranks, death and return | parallel | cloud | T-050 | merged |
| T-054 | A match that ends | parallel | cloud | T-050 | merged |
| T-056 | No attack orders on what you cannot see | parallel | cloud | T-050 | merged |
| T-059 | A whole match over the network | serial | cloud | T-051, T-052, T-053, T-054, T-056, T-030 | merged |
| T-061 | Pace learned from the best | parallel | cloud | none | merged |
| T-066 | Bots play a whole match to a winner | parallel | cloud | T-051 | merged |
| T-067 | A death, a price and a rank that matter | parallel | cloud | T-051, T-053 | merged |
| T-068 | Camps that bite and break | parallel | cloud | T-059, T-065, T-082 | merged |
| T-069 | The Smith in a real match | serial | cloud | T-066, T-076, T-079, T-080, T-092 | merged |
| T-070 | The Forged Guard | serial | cloud | T-069, T-110, T-112, T-123, T-131 | todo |
| T-071 | Measure the pace again | serial | cloud | T-066, T-068, T-070, T-076 | todo |
| T-072 | Minions and camps answer at once | parallel | cloud | T-059 | merged |
| T-073 | See the whole match in Unity | serial | pc | T-049, T-072, T-081 | merged |
| T-074 | Tell the player what things are worth | serial | pc | T-070, T-088, T-091, T-099, T-104, T-112, T-113, T-114, T-117, T-119, T-121, T-123, T-125, T-128, T-129, T-131, T-133, T-134, T-147, T-148, T-150 | todo |
| T-075 | Jinwoo, a face worth a close-up | parallel | cloud | T-058 | merged |
| T-076 | The bounty, as League does it | serial | cloud | T-061, T-067 | merged |
| T-077 | What ping we build for | parallel | cloud | T-030 | merged |
| T-078 | Jinwoo moves and hits like a champion | parallel | cloud | T-048, T-058, T-075 | merged |
| T-079 | No minion stands still for good | parallel | cloud | T-067 | merged |
| T-080 | Recall | parallel | cloud | T-059, T-065 | merged |
| T-081 | Bots fill the empty seats | serial | cloud | T-059, T-066, T-080 | merged |
| T-082 | A punch reaches who walks away | serial | cloud | T-064 | merged |
| T-083 | Nobody jumps in a crowded charge | serial | cloud | T-064, T-068 | merged |
| T-084 | Who gains from lag, checked by itself | parallel | cloud | T-077, T-065 | merged |
| T-085 | Short corrections glide | serial | cloud | T-077, T-080, T-091 | merged |
| T-086 | Braum's Rampart | serial | cloud | T-068, T-092, T-103, T-126 | merged |
| T-087 | Verdicts by cause, before hero four | parallel | cloud | T-082 | merged |
| T-088 | Jinwoo alive in the match | serial | pc | T-073, T-078 | merged |
| T-089 | Sounds of the duel | parallel | cloud | T-078, T-093 | merged |
| T-090 | The attacker steps after him | serial | cloud | T-068, T-082, T-087 | merged |
| T-091 | The match says who is who | serial | cloud | T-073, T-081 | merged |
| T-092 | Jinwoo's guard is a boxer's block | serial | cloud | T-081, T-083, T-090 | merged |
| T-093 | Jinwoo's stance, his block, and a real ultimate | parallel | cloud | T-078 | merged |
| T-095 | Stats, items and trees, as a design | parallel | cloud | T-061 | merged |
| T-096 | Brush that is fair | parallel | cloud | none | merged |
| T-097 | Bots a person can beat | serial | cloud | T-092 | merged |
| T-098 | Our own playtest | parallel | cloud | none | merged |
| T-099 | The end of a match | serial | cloud | T-088, T-091 | merged |
| T-102 | Stats and levels, as plain rules | parallel | cloud | none | merged |
| T-103 | Every press counts | serial | cloud | T-092 | merged |
| T-104 | Attack-move, and heroes that hit back | serial | cloud | T-070, T-103, T-111, T-112, T-119, T-123, T-131 | review |
| T-105 | Kite's Turn without split-second timing | serial | cloud | T-086, T-110, T-112, T-123, T-131 | in flight |
| T-109 | Items and the shop, as plain rules | parallel | cloud | T-102 | merged |
| T-110 | Stats and levels alive in the match | serial | cloud | T-069, T-086, T-092, T-102, T-103, T-095, T-097, T-098, T-109, T-116, T-118, T-119, T-122 | merged |
| T-112 | Attack speed and haste follow the sheet | serial | cloud | T-110, T-127 | in flight |
| T-111 | One look for the whole screen | serial | cloud | T-099 | merged |
| T-113 | The shop on screen | parallel | cloud | T-099 | merged |
| T-116 | The dash starts on time | serial | cloud | T-103 | merged |
| T-117 | Choosing a spec on screen | parallel | cloud | T-099 | merged |
| T-118 | Specs as plain rules | parallel | cloud | T-095, T-109 | merged |
| T-119 | The Smith over the network | serial | cloud | T-069, T-099, T-103, T-115, T-116, T-106 | merged |
| T-120 | A bot between beginner and regular | parallel | cloud | T-097, T-086, T-112, T-124, T-131 | todo |
| T-121 | The Smith and the wall on the ground | serial | cloud | T-086, T-111, T-119 | merged |
| T-122 | Two item passives on one hit | parallel | cloud | T-095, T-118 | merged |
| T-123 | Buying in a match | serial | cloud | T-109, T-110, T-112, T-113 | review |
| T-124 | Bots know the Smith | parallel | cloud | T-097, T-119, T-123 | review |
| T-125 | From the start to a match and back | parallel | cloud | T-106, T-111, T-114 | review |
| T-126 | The rehearsal for six costs less | parallel | cloud | none | merged |
| T-127 | Crits and prices as in League | serial | cloud | T-095, T-109, T-118, T-122, T-110 | review |
| T-128 | A quiet frame stays quiet | parallel | cloud | T-111 | merged |
| T-129 | The screen of a real MOBA | parallel | cloud | none | in flight |
| T-130 | Skill trees alive in the match | serial | cloud | T-110, T-118, T-122, T-123, T-127, T-124 | review |
| T-131 | Passives of items alive | serial | cloud | T-123, T-130 | in flight |
| T-132 | The real Steam connection | parallel | pc | T-106, T-115 | review |
| T-133 | Sounds in the game | parallel | cloud | T-089, T-114 | review |
| T-134 | Shop, choice and settings open in a real match | serial | cloud | T-113, T-114, T-117, T-121, T-123, T-130 | review |
| T-135 | Everything that is not a hero | parallel | cloud | none | in flight |
| T-136 | Sable, the zone mage | serial | cloud | T-110, T-105 | review |
| T-137 | Vex, the assassin | serial | cloud | T-110, T-105 | review |
| T-138 | Mira, the battle mystic | serial | cloud | T-110, T-105 | review |
| T-139 | The path test never goes red by chance | parallel | cloud | none | merged |
| T-140 | Sable's body and moves | parallel | cloud | none | in flight |
| T-141 | Vex's body and moves | parallel | cloud | none | in flight |
| T-142 | Mira's body and moves | parallel | cloud | none | in flight |
| T-143 | The host chooses how strong the bots are | parallel | cloud | T-106, T-115 | merged |
| T-144 | A guessed tick makes no garbage | serial | cloud | T-116 | review |
| T-145 | No dash that never comes | serial | cloud | T-116 | merged |
| T-146 | Friends meet and play over Steam | serial | cloud | T-132, T-143 | review |
| T-147 | A pen for the new look | parallel | cloud | none | in flight |
| T-148 | Sounds that warn | parallel | cloud | T-133 | in flight |
| T-149 | Trees of Sable, Vex and Mira alive | serial | cloud | T-130, T-136, T-137, T-138 | in flight |
| T-150 | Every setting does something | serial | cloud | T-134 | in flight |
| T-151 | Reading a snapshot makes no garbage | serial | cloud | T-144 | in flight |

## Phase 4

| Ticket | Title | Lane | Machine | Blocked by | State |
|---|---|---|---|---|---|
| T-043 | Skill choices as plain rules | parallel | cloud | none | merged |
| T-060 | Braum sweeps, braces and charges | parallel | cloud | T-050, T-055 | merged |
| T-062 | Trees that give and take | parallel | cloud | T-095, T-122, T-127 | todo |
| T-063 | Every ability against every ability | parallel | cloud | T-060 | merged |
| T-064 | Kite the archer | parallel | cloud | T-056, T-060, T-065 | merged |
| T-065 | What the first matrix found | serial | cloud | T-060, T-063 | merged |
| T-094 | A room for six friends, as rules | parallel | cloud | none | merged |
| T-100 | Rooms over the network | serial | cloud | T-094 | merged |
| T-101 | Braum's body and moves | parallel | cloud | T-075, T-078 | merged |
| T-106 | The game client can join a room | serial | cloud | T-099, T-100 | merged |
| T-114 | Keys and settings | parallel | cloud | T-099 | merged |
| T-115 | A server in a box | parallel | cloud | none | merged |
| T-107 | A bare machine can build it | parallel | cloud | T-016 | merged |
| T-108 | Kite's body and moves | parallel | cloud | T-075, T-078 | in flight |
