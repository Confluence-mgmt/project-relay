# The sound workshop

    python3 Tools/sound/fetch.py                    # once: 33 recordings, about 150 MB, to ~/.cache/relay-sound or $RELAY_SOUND_HOME
    python3 Tools/sound/make.py [event ...]         # makes ogg/, unity.csv and made.json
    python3 Tools/sound/mix.py OUT [FILMS]          # a board of all sounds, a test with closed eyes, and the film with sound
    python3 -m unittest discover Tools/sound/tests  # on the finished files. Needs no recordings

Needs numpy, scipy and ffmpeg (Pillow for the film). How to make a hit heavy, and all licences: `docs/sound/HOW.md`.

| File | Is |
|---|---|
| `sounds.toml` | **The table:** which event plays what, how loud, how important, when. Change the mix here |
| `recipes.py` | Each sound as a stack of layers |
| `dsp.py` | Cut, pitch, noise, ring, room, loudness |
| `sources.toml` | The recordings: page, file, checksum |
| `ogg/`, `unity.csv` | What ships. 62 files, 0.6 MB, mono, 48 kHz |

## What Unity must hook up

1. **Import** the ogg files as mono, `Decompress On Load`, no normalising. One AudioSource per voice from a pool, no new objects in a fight.
2. **Play** by `unity.csv`: pick one of the files by chance, never the last one again. Volume as given, pitch by chance between `pitch_low` and `pitch_high`.
3. **Start.** `cast`: at the server's start tick plus `at_tick`, may be predicted. `server`: only on the server's event. `local`: with the clip. If an event comes late,
   start it at once and never skip into it, unless it is more than 4 ticks old: then leave it out.
4. **Stop** `q_swing`, `q_load`, `r_spin` and `r_fly` with a fade of 40 ms when the move ends early (stun, death) or the dragon hits.
5. **`w_miss`** plays on tick 6 only if no block came. **`w_power`** starts 6 ticks after the block. **`r_execute`** plays over `r_hit` when the server says he killed.
   **`basic_far`** goes with the lunge, when the foe is further than 2.3 metres. **`gold`** is heard only by the one who gets it.
6. **Give way.** A sound with `duck_db` lowers every sound with a higher priority number for `duck_ms`, then lets go over 180 ms. Five mixer groups, one for each priority.
7. **Voices.** At most `voices` of one event. In a big fight drop priority 5 first, then 4. At most four minion hits at once (SPEC 18).
8. **Place.** Left and right from where it is on the screen, 60% at most. Full volume up to 6 metres from the middle, silent at 22. Priority 1 never falls below -9 dB
   while it is on the screen.
9. **Options.** Its own slider for effects. A caption or a mark for priority 1, because sound may be off (SPEC 19).
