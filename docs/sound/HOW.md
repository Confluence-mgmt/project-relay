# How the duel sounds

23 December 2026, T-089, second round, and T-133. The tool is `Tools/sound`, the numbers of every file are in [TABLE.md](TABLE.md).

## The idea

Michael on the first round: "horrible, literally like troll". His compass: Lee Sin, a fast fist fighter with force inside. We take the feeling, never a sound.

- **Dry** for what is quick: punches, the four jabs of Q, a held block. A slap, a wooden knock, a little weight, and gone in about a tenth of a second.
- **Chi** for what is great: the last blow of Q, the heel of R, the dragon. The same dry blow, a little deeper, and behind it air, a low glow and fire.
- So the ear gets four short ticks that climb, then one that opens up. No voice, no growl, no long whoosh before a blow.

## What the best say, and what we do

| Source | What we take |
|---|---|
| [Riot, clarity in League](https://www.riotgames.com/en/news/dev-clarity-in-league) | What does more damage draws more attention, and a stun must stand out. Our order of loudness follows it, and a test holds it |
| [Sandy Zhou, sound designer at Riot](https://www.player.one/ip-half-second-how-sandy-zhou-designs-iconic-combat-sound-league-legends-162346) | First the cue tells what happened, then who it was. One needs variations, or the best sound tires. Fix a muddle at attack and tail, not with volume |
| [What makes hits feel heavy](https://exputer.com/features/what-makes-combat-hits-feel-heavy-action-games/) | A bright layer for the contact, a middle for the body, a low one for weight, a short tail. A sound that comes late cuts the blow loose from the picture |
| `SPEC.md` 18 | Four rising ticks and a bass hit for Q, metal only when a block worked, a short cut of air for E, a rising rumble and a crack for R, an own sound for the dragon's kill |

## Rules

1. **On the frame.** The files start with the blow, or say with `mark` how far in it is. Within 4 ms, a test measures it. Ticks are compared with `JinwooKit` and the clips.
2. **A swing is not a hit.** The sleeve always sounds, quietly. The blow sounds only once the server has confirmed it. A miss is a sleeve and then nothing.
3. **Steel means stopped.** The first blow he blocks rings, high and clear, for half a second. The next ones on the same block are leather and wood with a glint, so three in a row do not turn into bells. Only the dragon's kill has a little of it too, over a low gong.
4. **Three to five takes** for what repeats, never the same twice in a row, and a small random pitch on top. The jabs go in order instead.
5. **Even.** Every take of a sound is within half a dB of its number, measured over 200 ms with the curve of ITU-R BS.1770. The usual 400 ms are longer than a punch.
6. **Room.** The four great sounds push the rest down 4 dB for about a tenth of a second. Below 60 Hz there is next to nothing.
7. **Mine first.** Another hero's moves are 5 dB down, minions among themselves 9. Full volume up to 6 m, 6 dB less at 14 m, silent at 26 m, and duller on the way.

## Rights

21 recordings are used, those in `Tools/sound/sources.toml`. All are single strokes on drums, wood and iron by Versilian Studios.
Their words: "This collection is under a Creative Commons 0 license" (README) and "professionally recorded and edited" ([their page](https://versilian-studios.com/vcsl/)).
We read both, and the full text of the licence in their repository. Each file is byte for byte the one they put there themselves in March 2018. Everything else is made from numbers in `recipes.py`.
Nothing of round one is in here, neither a file nor its history.

## Sound against picture

Measured in the finished film of 61 seconds, decoded again. All 20 blows of Jinwoo's moves: the sound is up 1 to 3 ms after the frame it belongs to begins.
In 17 the flash of the picture is on that same frame. In 3 small ones it needs one more frame to grow, there we looked at the pictures: it begins on the frame of the sound.
The film shows no minion, gate, gold or kill. They stand at its end with a line of text each, and after them the same Q as mine, as another hero's, and from 17 m away.

## What we could not do

The builder is a program and hears nothing. It measured: loudness, spectrum, the moment of each blow against the picture, and looked at spectrograms.
Whether it feels like a fist only a person can say. If something is wrong, name the sound: one function in `recipes.py`, one command, new file.

## In the game

T-133. `Game/Assets/Relay/Runtime/Sound`, tested in `SoundTests` with a stand-in for Unity's voices, once with a real key against the real server.

| Part | Does |
|---|---|
| `SoundTable.cs` | `sounds.toml` as code. Made by `make.py unity`, a test compares them |
| `SoundBook` | What happens in the match becomes sound. A hero with a body tells it by his cues (`HeroStage.Cues`), one without by his casts |
| `SoundMix` | Distance, side, dullness, and how far the great blows push the rest down. The same rule as `mix.py` |
| `SoundPlayer` | Twelve voices, made once. When all are busy the least important one gives way |

- **My own press.** The sleeve, the leap and the heel sound with my own picture, before the server has answered. Whether a blow hit, was blocked, stunned or killed is heard only on the server's word, as it is seen (`docs/MUST-HOLD.md`, line 3).
  With a bad connection the knock of my own punch is therefore late by the way there and back, exactly like its flash.
- Kite's Turn is over at once, so nothing plays it ahead. It is heard on the press when it is ready and nothing holds her, and not again when the answer comes.
- After a gap, a window that hung or a connection that did, the past is not made up for: what the server says of a time more than half a second ago is not heard,
  and a sound that is 0.12 s late is dropped.
- One blow on five minions is one knock: a hero is heard before a gate, a gate before a camp, a camp before a minion.
- A block that rings is the first of its kind in 3 seconds or in the same raised guard. What was cut short stops within 60 ms, what was still to come is not heard.
- Nothing is heard of who is in the fog: the server does not tell it. The Smith's coming, his fall and his end, and a gate, are heard on the whole map, quietly.
- A gate, a wave, a camp, the Smith, a takedown, victory and defeat have sounds of their own. The shop says itself what it did (`ShopWindow.Heard`), `Sound.Choose` waits for the choice of a spec.
- Loudness hangs on the sliders of the settings: everything, fights, interface. They are read from the player's file at the start.
- Unity's sound buffer is 512 samples instead of 1024, or each blow would come up to 20 ms late. If it crackles on a weak PC, that is the number.
- **Signs, before it happens** (`SoundSigns`, T-148). A reed, because nothing else in a fight sounds like one. Two pulses: an enemy's ultimate comes at me, or his wall
  rises under my feet. Three that climb: the same, or a gate, and it may kill me. That one is the loudest sound of the game, nothing takes its voice and nothing pushes it down.
  One low pulse: a gate has turned on me. Two beats of a heart: less than a quarter of my health, once until I have a third again.
- "May kill me" is a careful guess: half as much again as the kit's own damage, plus what finishes off, against health and shields. The game does not know the enemy's items or level here.
- A sign is made only from a hero, a shot, a seam or a gate that the server shows this player. Tests put the enemy into the fog and hear nothing.
- The clock is public: one horn for the first wave, two and a drum for each wave with rams, a great bell at 15:00. Recall has a beginning, an end and a break, a hint for the rams' road sounds for our side.
- `SoundBook.IsCrit` and `SoundBook.Worked` wait for the server: no message tells of a crit or of a passive yet. Whoever puts them on the wire writes one line each.
- Braum is plain on purpose, he gets a new kit. Kite has a short string, thin air and a dry tick.

## Open

25 December, from the review of T-148. None of it is wrong enough to wait for.

- **Jinwoo's leap.** The sign takes his ultimate from where he stands at the press. He leaps up to 2 m first, or less far when a body is in his way.
- **"May kill me" and shields.** All shields count in full, also one that ends before the blow. The guess knows neither the enemy's items nor his level.
- **The length of a seam.** The sign uses the seam's own length and a rounded end. Nobody has compared the ends with the rule that hurts.
- **A dead gate.** What a gate that has fallen still had in the air has no sign and no test.
- **After the end.** The signs are silent once the result is there. No test holds that.
- **An old recall message** is dropped after half a second, and **the recall sound that stops** when the recall ends is not tested either.
- **The late horn.** After a gap of up to three seconds the horn of a wave still sounds, a little late.
- **A crit by another hero** is heard like his other blows, 5 dB down. No test yet, because no message tells of crits.
- **Nobody has listened.** The films are not in the repo: `make.py film` makes the first one again.
- **Unity has not opened the files.** `SoundImportTests` checks the import settings on the PC. Listen for crackling there: the buffer is 512 samples.
- **Silent until the server tells it:** crits (`SoundBook.IsCrit`), passives of items (`SoundBook.Worked`, T-131), pings of the team.
- **The Smith's strike aimed at me** has no sign of its own yet. It belongs into `SoundSigns.cs`. Steps and the bed of the map come with the real map, music and voices last.
