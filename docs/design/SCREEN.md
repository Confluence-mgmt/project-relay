# The screen

How the screen looks and why (T-129, 23 December 2026). Order from Michael: League's layout and flow, our own pictures (R129). **Round 2**, after the first blind judge.
Still to come: Tab, death, the locked ultimate, the choice at 2:00, 3440 x 1440, the abilities of Braum and Kite, the other spec signs.

## What we take from League, and what not

We take where things stand, their size against each other and the order in which the eye reads them. We take no picture, frame, letter, name or ornament. This page was written from knowing the game, no picture of theirs was
opened, saved or traced. Everything seen is made here by `Tools/interface`: metal by numbers, things modelled in Blender, our own three heroes.

| Where | What | Why there |
|---|---|---|
| Bottom middle, 880 wide | One console: stats, portrait with the level and a ring of experience, sign of the spec, Q W E R, health, layers of the spec, six items, gold, recall | The eye is on the hero in the middle of the picture. What it needs in a fight is straight below it. The buttons stand higher and are larger than the rest |
| Bottom right, 384 x 224 | The small map, his two friends above it with health, level and a green light when their ultimate is ready | One look into one corner answers "where is everybody and how are they" |
| Top right | Score, kills / deaths / assists, last hits, clock. Below it who killed whom | Read in calm moments, so it is far from the fight |
| Top middle | Gates that stand, the Smith's clock and seals. Below it the great news, for a few seconds | Ours, League has no Smith |
| Over the heads | Level, name, health with a mark each 100 and a heavy one each 1,000, white where a hit just took something. Green is he, blue friends, red enemies | |
| Under the clock | The Smith's line, or the great news | The Smith always keeps this place. News waits until his line is gone |
| Left edge, from 262 down | The choice at 2:00 and 6:00: a line with the time left, two cards of 368 x 152 | The one place where nothing else ever stands, so the choice and the Smith never meet at 6:00 to 6:14. It covers a strip of the world for 15 seconds at most |
| Shop | Left: what to buy next, then the whole build. Middle: everything by kind, then middle parts, then parts. Right: the chosen thing, "total" and "left", its tree in three levels. Below: his items, sell, undo, gold, buy | It leaves the console and the small map free, so that he sees the game while he shops |

## Look

A forge at a crossroads: hammered dark steel with worn edges, a thin brass inlay, ember light from below. Light comes from the upper left, everywhere.

| Colour | Hex | For |
|---|---|---|
| Parchment | F2E8CF | letters |
| Quiet | A09E96 | second line |
| Gold | FFCE5C | gold, prices he can pay |
| Too dear | 8E8C86 | prices he cannot pay |
| Brass | DEAA54 | what can be used, keys |
| Ember | FF7A28 | the one button to press, ready |
| Own, friend, enemy | 48BA42, 3A84EC, E23A2C | bars |
| Grounds of the icons | fighter 963A18, tank 2C684A, marksman 966C22, assassin 542C8A, mage 3042AC, support 247680, boots 705236, middle part 705442, part 4A505E | the kind is seen before the thing |

Letters: Grenze for names and headings, Inter for everything that is read or counted. Nothing under 11 pixels at 1080 lines.

Sizes at 1920 x 1080: ability 70, sign of the spec 44, item 46, health 360 x 26, portrait 116, icon in the shop 54, part 42, chosen thing 72.

## Rules of the picture

- **He finds himself at once (R134):** a gold-white ring of 1.3 times an ally's, a light rim round his body, a health bar 20% longer and taller. Friends blue, enemies red, above the head and in the team panel alike.
- **A filled area with a hard red edge means one thing: an enemy hits here.** Own areas are a thin pale line.
- **One loud button in a window.** While a thing is chosen in the shop, that is "Buy". Quick buy (V) becomes an outline. With nothing chosen it is the loud one.
- One idea in a picture: Q the gauntlet, W the crossed gauntlets, E the boot, R the dragon's head. Same models as the heroes, same light and same brush as the items.
- "Builds into" stands under the mouse, with the part one points at. Every filter sign shows its word there too.
- Heads on the small map push each other apart. A thin line leads to the true place when one had to move.
- Messages, bars and the small map use the names of the heroes. Two heroes of one name differ by the colour of their team.
- Prices have room for five characters ("3,100"), also under the small parts.
- A button that waits keeps its picture readable: a third darker where the time is still to run, and the seconds in the middle.

## Window sizes

| | 1920 x 1080 | 1280 x 720 |
|---|---|---|
| Interface | 1 | 0.75, not 0.67. Smaller letters cannot be read |
| Smallest letter | 11 | 10 |
| Console and small map | 118 pixels between them | 8 pixels between them. Larger than 0.75 does not fit |

## Is IMGUI enough?

Counted, not timed. Unity is only on Michael's PC, so nobody knows the milliseconds yet.

| Calls to draw in one frame | Pictures | Texts | Calls as `HudPen` does it, a text with its shadow counts twice |
|---|---:|---:|---:|
| Today, quiet match | | | 124 |
| Today, everything at once | | | 161 |
| New fight | 153 | 59 | about 270 |
| New shop with the console | 336 | 155 | about 650 |

Today is counted by the cloud stand-in for Unity (`Engine.Writing`), the new screen by the program that made the pictures. A frame that never changes is already one picture in these numbers.

**What we propose, to be proven on the PC:** the screens go on calling `HudPen`, and `HudPen` stops calling IMGUI. It collects everything as rectangles in one mesh, with all small pictures in one large one and the letters from Unity's own font
picture. Then a frame is a handful of draws, the tests in the cloud stay as they are, and the round sweep over a waiting button is a small shader, which IMGUI cannot give us in a clean way. Unity's Canvas would do the same but means writing every screen anew.
**The test that decides:** one scene, 650 pictures and texts, three ways (IMGUI, this mesh, Canvas), milliseconds and new memory a frame on the PC. Under 0.5 ms and no new memory wins. Until then nobody rebuilds a screen.

Memory: 56 pictures of 256 x 256 are about 5 MB compressed with their small copies (one byte a pixel, and a third more). The frame of the shop is 4.6 MB raw. Cut into corners, edges and a ground that repeats, it is far less.

## In the pictures that is not in the game

- Prices, parts and stats of the items come from the table of T-127, which is not on main yet. His own stats are rounded by hand from `STATS.md`.
- Items have no buttons (`ITEMS.md`). The numbers on their places are only their order. A number in the middle is the time until a passive works again.
- The road and the minions stand in for the real ones. The same fight is used for the choice at 6:00, so level and items are too high there. Heroes, dragon and light come from our own game files, at the size of the real camera.
