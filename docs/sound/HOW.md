# How we make sound

T-089, 23 December 2026. The tool is `Tools/sound`. The film with sound is outside the repo: `/home/claude/keep/jinwoo-sounds/`.

**In three lines for Michael:** every punch, kick and block has its own sound, made from old film recordings that are free to use and from code. A perfect
block is the only sound that rings clear and long, and everything else steps back for half a second. The maker cannot hear: numbers were checked, taste was not.

## What the best do

| What they do | Source | What we took |
|---|---|---|
| A hit is a stack: a short bright contact, a fuller middle, a low layer for weight, a brief tail. The low end alone can make the same blow light or crushing | [eXputer on heavy hits](https://exputer.com/features/what-makes-combat-hits-feel-heavy-action-games/) (a magazine, no developer quotes) | Four layers in every recipe: crack, body, weight, tail |
| Sound even slightly after the contact feels loose | same | Hits start on their first sample, on the server's tick. A test holds it |
| Faster game, faster sounds. The size of a hit follows its damage. Ducking lets each hit come through. Shared hits for simple punches, own sounds for special moves | [A Sound Effect on Mortal Kombat 1](https://www.asoundeffect.com/mortal-kombat-1-game-audio/) | A light hit is a third of a second. A ladder of volumes. Ducking by priority |
| The more damage, the harder the control, the easier to dodge, the more a spell should stand out | [Riot, Clarity in League](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/) | Priorities. The load before Q's last blow is audible to the enemy, because then he can stop it |
| Few variations on purpose, so players learn a sound and react faster | [Audiokinetic on Overwatch, part 2](https://www.audiokinetic.com/en/blog/overwatch-game-audio-using-wwise-part-2/) | Perfect block, stun and death: one file, no change of pitch |
| Judge by importance, not by "the loudest wins" | [PC Gamer on Overwatch](https://www.pcgamer.com/uk/how-overwatch-uses-sound-to-pinpoint-threats-you-cant-see) | Five priorities. The lowest give way first |
| Files of a kind equally loud first, then set the levels in steps | [Audiokinetic on loudness](https://blog.audiokinetic.com/loudness-processing-best-practice-chapter-3-scalable-loudness-processing-for-games/) | All files at the same loudness. Only the table makes them louder or softer |
| Layers a few milliseconds apart, so their peaks do not pile up. Three or four versions of what repeats | [Splice on weapon sounds](https://splice.com/blog/design-weapon-sound-video-games/) | Starts 0 to 10 ms apart. Three versions, never the same twice in a row |
| About -23 LUFS for the whole | [Game Developer on loudness](https://www.gamedeveloper.com/audio/standardizing-loudness-in-virtual-reality) | The film measures -22.9 LUFS, true peak -4.1 dB |

We read these pages through a summary, not word for word. Lost Ark and League were the compass for weight and clarity. No sound of theirs was opened, measured or copied.

## Our rules

1. **One meaning, one sound.** Metal ringing means a perfect block and nothing else. So raising the guard is only leather and air.
2. **Dull means bad for me.** A blow he takes has no crack and no metal. A blow he gives has both.
3. **Silence hits hardest.** Before Q's last blow everything is drawn in, then there is a gap of about one tick.
4. **Count along.** The four quick blows of Q climb: 0, 2, 4, 7 half tones.
5. **Start with the cast what is mine, with the server what is a hit.** A hit sound for a hit that did not happen is a lie.
6. **Weight must survive a laptop.** At least a quarter of every sound lies above 180 Hz.
7. **Same place for all.** One short stone yard round everything. The files are mono, the engine places them.

## Judging it

- `jinwoo-with-sound.mp4`: 24 s of fighting, then every event by name on a card.
- `closed-eyes.mp3`: twelve moments in the noise of a fight, four of them perfect blocks. `closed-eyes-answers.txt` has the answers. Pass: all four found, none too many.
- For a blind judge: that film beside clips of finished games with their sound, names removed. We had none to add.

**Verdicts: none yet.** Neither Michael nor a judge had listened when this was written.

## Where the recordings come from

| Source | Licence | What we did |
|---|---|---|
| [USC sound effects collection](https://blog.archive.org/2023/05/20/crash-bark-boom-the-usc-sound-effects-library/) on the Internet Archive: Red, Gold and Sunset Editorial libraries, saved by Craig Smith | CC0 1.0 on each item's page. The Archive's own post names no licence and speaks of "assumed sources" | Used. Every file with its page and checksum in `Tools/sound/sources.toml`. We left out recordings that name a film studio or a film |
| Code: whooshes, cracks, low tones, the bell of the block, the coins' two notes, the room | Ours | Used |
| freesound.org, pixabay.com | - | Their robots.txt shuts agents out. Left alone |
| bigsoundbank.com | Its own CC0-like licence | Its robots.txt closes the audio folder to every bot. Left alone |
| commons.wikimedia.org | - | Its search is closed to bots. Left alone |
| kenney.nl, opengameart.org | CC0 | Refuse agents. Left alone, as in T-078 |
| [Sonniss](https://sonniss.com/gameaudiogdc) | Free to use, but no loose files in a public repo | Not used. The best step up once the repo is private |

**A risk to know:** the Archive's CC0 marks are set by whoever uploads. We saw commercial game music marked CC0 there, so a mark alone proves nothing. We trust this
collection because the Archive's own curator put it up and its origin is told openly. Before a paid release a person should confirm it once. If it ever falls, the recipes
stay and only the recordings are exchanged.
