# Michael's vision for the design

His own direction, said on 22 December 2026, 16:10. It outranks our defaults and, where they differ, the BUILD numbers in
`SPEC.md`. Read it before any work on gold, death, jungle, the Smith, skill trees or a new hero. A ticket is named for every
point, so nothing here waits on memory. A point leaves this file only when he says so.

**In one line:** borrow where efficient, innovate and create where most rewarding.

## 1. Pace: learn from the people who solved it

League of Legends and Dota spent millions on how a match should feel. League's balance team keeps more than 200 champions
fair. So gold, respawns, jungle timers, the boss in the middle and what it gives must start from how those developers think:
what each rule does to the pace, to comebacks, to risk. Then we change what gives us something new and cool.

- Answered on 22 December by **T-061** in `docs/design/PACE.md`: 29 sources and hundreds of our own matches. Built by T-067 to
  T-070, measured again by T-071. Ours: the camp that breaks under a perfect block, and the Forged Guard from the Smith.
- Gate: no balance pass and no Smith in a real match before T-061 is answered.

## 2. Skill trees: every tree gives and takes

- The number of trees follows from the hero's archetypes. Some heroes get two, some three.
- A tree changes who you are in the fight. "More damage" is not a tree. Each one gives something up for what it gains.
- Jinwoo: one tree is the **full damage fighter**, squishy, deadly if his burst lands. The other is the **bruiser**, for a match
  in which he would be one-shot otherwise: tougher, for example defence that stacks when he hits, up to a cap.
- A mage: for example wide area magic against single target magic with more effect or more use.
- The same thinking for every hero: tankiness against damage, area against single target, damage against use for the team.
- Today's spec does not do this for Jinwoo: Asura and Iron Fist are both damage trees.

- Ticket: **T-062**. Gate: no ticket may build a hero's trees before T-062 has settled them.

## 3. Every ability against every ability

Before the roster grows, an agent plays every ability against every other one: Jinwoo's Q into the mage's W, his W against her
Q, and so on, every pair, both ways, at every moment that matters. We learn where it breaks, where it feels janky, where it
could be better and what the animation has to show.

- First result, 22 December: 165,785 short matches of Jinwoo and Braum, 66 pairs, ten findings, six rules changed (T-065).
- Ticket: **T-063**. It starts with Jinwoo against Braum as soon as both exist, and runs again for every new hero and tree.
- Gate: a hero is not finished before his row in the table is clean or each oddity is accepted in writing.

## 4. How heroes look and move: Lost Ark is the compass

Said on 22 December, 16:27, after the first look at our own Jinwoo.

- Jinwoo comes from Lost Ark's **Striker** and **Breaker**. How the class feels, moves and looks should point there. Its
  animations are the best he knows. We learn from it and make our own hero: no copied model, costume, face or clip.
- What that means: a handsome, calm, sharp face. Natural hair in fine layers. Ornate metal with worn edges and deep relief. A strong,
  elegant body. Big, fast, weighty moves with trails and a clear end pose.
- He sent two pictures and likes the second one better, because "he's like buff": big arms, broad shoulders, "a real breaker,
  striker, kind of like kung fu fighter kind of guy" with aura. From it: a powerful upper body over a narrow waist, huge
  forearms and gauntlets with a flame-like outline, a full mane of swept hair, layered cloth with red under a rich belt, boots
  with metal, a still and proud stance. Both pictures are kept outside the repo.
- His verdict on the first look: it belongs in our map, good. The gauntlets are sick, keep them. The clothing is fine and could be
  cooler. **The face is ugly and badly textured, the hair is not great.** Those two come first.
- **Order of work:** the game, its systems and its code come first. Art runs beside them in one slot and never holds them up.

- After the first film, 23 December: "We still need to actually build out the game, then we can nitpick visuals." Good: punches, Q, E,
  attacking on the move, death. Change: a fighter's idle with hands up, swaying, like Lee Sin. **W is a boxer's block held for about
  2.5 s, never a split-second press** (T-092). **R is a skill shot: a leap, a flip, the leg strikes down and shoots the dragon** (T-093).

- Tickets: **T-058** for the look. Each hero's animation ticket names the Striker and Breaker moves it learned from.

## 5. Stats and items: the heart of it

Said on 23 December, 00:45. "Stats are the most important thing in MOBAs. Gold is just a means of getting items, and items just a means
of increasing your stats", and most items have a passive too. "Tougher is not a stat." Use **League's system**, it is the straightforward one.

- Trees must scale with items and be written in stats, like "+2 defense, stacking up to 10".
- Names must say what a tree does. "Asura" says nothing.
- Kite the Hunter collects heads: all three enemies, then again, for stacking stats with a cap. Braum has Vanguard (super tanky, may taunt
  or have thorns) and Warrior (bruiser). His own examples are "just spitballing": be more creative than them.
- Sounds, first round: "horrible, literally like troll". Jinwoo should sound like Lee Sin, Braum like a World of Warcraft warrior, Kite like Ashe.
- Ticket: **T-095**. Gate: no tree and no balance pass before stats and items are settled.

## 6. After his first whole match, 23 December, 01:11

He played Jinwoo against bots in real Unity. "So far, I think this is incredible. Feels really good." Our game is "a little bit high APM", and
should be. Q and E feel good. To change: R casts far too slowly (R108), W must go where the cursor points (R109), bots are far too strong for
a person (R110), and enemies in the bushes feel too abusable (T-096). He wants to try the other heroes and give the same feedback.

## 7. The interface and the real look

Said on 23 December, 14:10, after the first pictures of the shop, the Smith and the skill tree cards.

- "This UI is horrible. We need to basically copy either the Dota UI or the League UI 1-to-1, and then just rebrand it." League's layout and
  flow, our own pictures (R129, T-129).
- The heroes are fine for now, the two trees for each hero too. The boss mechanics: "nice".
- "We need to get way more done" before any human test. Core first, then the real look, then he tests (R130).

