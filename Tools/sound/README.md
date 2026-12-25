# The sound workshop

Every sound of the duel is a recipe in `recipes.py`. The table `sounds.toml` says how loud it is, how many takes it has and on which tick it plays.
Why they sound the way they do: `docs/sound/HOW.md`. All of them, measured: `docs/sound/TABLE.md`.

Needs Python 3.11 or newer with `numpy` and `scipy`. Pictures also need `Pillow`, films need ffmpeg.

    python3 -m unittest discover Tools/sound/tests                     # the finished files against table, rules and clips. No recording needed
    python3 Tools/sound/make.py fetch                                  # once: the recordings, from their maker, fingerprints compared. Outside the repo
    python3 Tools/sound/make.py made basic_hit                         # makes one sound again, or all without a name
    python3 Tools/sound/make.py unity                                  # SoundTable.cs for the game, and the import settings
    python3 Tools/sound/make.py table                                  # then this
    python3 Tools/sound/make.py pictures out.png                       # time across, pitch up
    python3 Tools/sound/make.py film in.mp4 out.mp4                    # lays them under the film of T-093 and compares the blows of sound and picture

`RELAY_SOUND_HOME` moves the folder of the recordings (`~/.cache/relay-sound`).

| File | Does |
|---|---|
| `Game/Assets/Relay/Resources/Sound/` | The finished files, 48 kHz, 16 bit, one channel, with their import settings |
| `made-from.json` | Which recordings are in each of them |
| `sources.toml` | Where the recordings come from, their maker's own words, and a fingerprint of each |
| `sounds.toml` | Loudness, takes, what plays when, distance. The game has it as `SoundTable.cs` |
| `recipes.py` | One function per sound |
| `dsp.py` | Filters, layers, loudness, and what the tests measure |
| `mix.py` | How loud and how dull something is from how far away |

A new recording goes into `sources.toml` first, with its maker's sentence, and only then into a recipe (ruling R104). A test refuses a sound without it.
