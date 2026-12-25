# Art in the repo, and whose it is

The repo is public, so every model, picture and clip in it is listed here before it goes in (ruling R104). Checked 23 December 2026.

| File | What | Whose |
|---|---|---|
| `Game/Assets/Relay/Resources/Heroes/Jinwoo/body.bytes` | His mesh, skeleton and weights | Began as MakeHuman's base mesh, shape targets and weights (CC0, see below). Shaped, dressed and rigged by `Tools/characters`. Clothes, hair and gauntlets are ours |
| `Colour.png`, `Relief.png`, `Metal.png`, `HairColour.png`, same folder | His skin and hair | Ours, painted by `Tools/characters/factory/paint.py` and `heroes/jinwoo*.py`. No picture of MakeHuman's is in it |
| `Effects.png`, same folder | All his fire | Ours, drawn by `Tools/effects/sheets.py` |
| `dragon.bytes`, same folder | The dragon of his kick | Ours, sculpted from numbers by `Tools/effects/dragon.py` |
| `moves.bytes`, same folder, and `Tools/animation/fbx/` | His moves | Ours, posed in `Tools/animation/clips` |
| `Game/Assets/Relay/Resources/Sound/`, 151 `.wav` files, listed below | All sounds | Ours, made by `Tools/sound/recipes.py` from numbers and from 21 recordings by Versilian Studios, CC0, see below |
| `Game/Assets/Relay/Resources/Interface/Grenze-SemiBold.ttf` | Letters for titles and names | The Grenze Project Authors, SIL Open Font License 1.1, see below |
| `Inter-Medium.otf`, `Inter-SemiBold.otf`, same folder | Letters for text and numbers | The Inter Project Authors, SIL Open Font License 1.1, see below |

## Fonts

| Font | Source | The makers' licence, kept beside it |
|---|---|---|
| Grenze 1.003 | [Omnibus-Type/Grenze](https://github.com/Omnibus-Type/Grenze), `fonts/ttf` | `Grenze-OFL.txt` |
| Inter 4.000 | [rsms/inter](https://github.com/rsms/inter), as Debian's package `fonts-inter` hands it out | `Inter-OFL.txt` |

Both makers say the same in the licence file of their project, and each font file says it again inside:

> This Font Software is licensed under the SIL Open Font License, Version 1.1.

It lets us use, bundle and sell them with the game. The copyright line and the licence go along, and the fonts are not sold by themselves. We did not change them.

## Sounds

The 151 files: `swing_1` to `_4`, `basic_hit_1` to `_5`, `jab_1` to `_4`, `q_last_1` to `_3`, `guard_up_1` to `_3`, `perfect_1` to `_3`, `guard_hit_1` to `_4`, `dash_1` to `_3`, `r_leap_1` to `_2`, `r_flip_1` to `_2`, `r_kick_1` to `_2`, `r_dragon_1` to `_2`, `r_hit_1` to `_2`, `r_kill_1`, `stun_1` to `_2`, `death_1` to `_2`, `minion_hit_1` to `_5`, `gate_hit_1` to `_3`, `gold_1` to `_3`, `arrow_shot_1` to `_5`, `arrow_hit_1` to `_5`, `thread_shot_1` to `_3`, `thread_hit_1` to `_3`, `turn_1` to `_2`, `vault_1` to `_3`, `rail_aim_1`, `rail_shot_1` to `_2`, `rail_hit_1` to `_2`, `heavy_swing_1` to `_3`, `bash_hit_1` to `_4`, `bash_big_1` to `_2`, `brace_1` to `_2`, `shoulder_1` to `_2`, `rampart_1` to `_2`, `minion_clash_1` to `_5`, `minion_shot_1` to `_3`, `gate_shot_1` to `_3`, `camp_strike_1` to `_3`, `slam_1` to `_2`, `gate_fall_1`, `takedown_1`, `smith_warn_1`, `smith_windup_1`, `smith_strike_1` to `_2`, `seal_break_1` to `_2`, `smith_kneel_1`, `claim_start_1`, `claim_broken_1`, `claimed_1`, `danger_deadly_1`, `danger_aimed_1`, `danger_gate_1`, `low_health_1`, `crit_1` to `_3`, `item_sign_1` to `_3`, `horn_wave_1`, `horn_rams_1`, `overtime_1`, `recall_1`, `recall_home_1`, `recall_broken_1`, `ping_1` to `_2`, `window_open_1`, `window_close_1`, `buy_1` to `_2`, `sell_1`, `refused_1`, `choose_1`, `victory_1`, `defeat_1`.

Maker of the 21 recordings: Versilian Studios LLC (Sam Gossner), [Versilian Community Sample Library](https://github.com/sgossner/VCSL). The maker says it himself in the README:

> This collection is under a Creative Commons 0 license.

Each recording with its place, its fingerprint and the maker's other sentences: `Tools/sound/sources.toml`. Which ones are in which file: `Tools/sound/made-from.json`.
The recordings themselves are not in the repo. `swing`, `r_flip`, `gold`, `turn`, `heavy_swing`, `minion_shot`, `danger_aimed`, `item_sign`, `horn_wave` and `ping` have none in them. CC0 asks for no credit. We name them all the same.

## MakeHuman

Source: [makehumancommunity/makehuman](https://github.com/makehumancommunity/makehuman) at commit `a8bc2d54ff0ac92e78ff71431b1023eda42bf482`.
The makers say it themselves in `LICENSE.md`, section C, about "the base mesh and proxies", "targets and modifiers" and more:

> These assets have been released under CC0 1.0 Universal.

The full legal text is `LICENSE.ASSETS.md` beside it. Section D says that they make no claim over what comes out of it either. CC0 asks for no credit. We name them all the same.
Their program is AGPL. We did not run it and nothing of it is in here.
