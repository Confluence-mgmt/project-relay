# How the duel sounds

23 December 2026, T-089, second round. The tool is `Tools/sound`, the numbers of every file are in [TABLE.md](TABLE.md).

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

23 recordings had been looked at, the ones in `Tools/sound/sources.toml` are used. All are single strokes on drums, wood and iron by Versilian Studios.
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

## What Unity must hook up

Everything stands in `sounds.toml`, and `made/` goes into the game as it is.

- `[[moves.*]]`: a row with `hit` plays when the server confirms that blow, any other on its tick. Start the file `mark` milliseconds earlier. If the confirmation is late, play the blow at once, not on the next tick.
- A basic on a minion plays `minion_hit`, on a gate `gate_hit`. `gold` comes 80 ms after the blow that paid.
- `r_dragon` is faded out within 60 ms when the dragon is gone. `r_kill` lies over `r_hit`.
- `[mix]` has distance, whose sound it is, who gives way, and how many at once.
