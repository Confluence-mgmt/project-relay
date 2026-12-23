# Art in the repo, and whose it is

The repo is public, so every model, picture and clip in it is listed here before it goes in (ruling R104). Checked 23 December 2026.

| File | What | Whose |
|---|---|---|
| `Game/Assets/Relay/Resources/Heroes/Jinwoo/body.bytes` | His mesh, skeleton and weights | Began as MakeHuman's base mesh, shape targets and weights (CC0, see below). Shaped, dressed and rigged by `Tools/characters`. Clothes, hair and gauntlets are ours |
| `Colour.png`, `Relief.png`, `Metal.png`, `HairColour.png`, same folder | His skin and hair | Ours, painted by `Tools/characters/factory/paint.py` and `heroes/jinwoo*.py`. No picture of MakeHuman's is in it |
| `Effects.png`, same folder | All his fire | Ours, drawn by `Tools/effects/sheets.py` |
| `dragon.bytes`, same folder | The dragon of his kick | Ours, sculpted from numbers by `Tools/effects/dragon.py` |
| `moves.bytes`, same folder, and `Tools/animation/fbx/` | His moves | Ours, posed in `Tools/animation/clips` |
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

## MakeHuman

Source: [makehumancommunity/makehuman](https://github.com/makehumancommunity/makehuman) at commit `a8bc2d54ff0ac92e78ff71431b1023eda42bf482`.
The makers say it themselves in `LICENSE.md`, section C, about "the base mesh and proxies", "targets and modifiers" and more:

> These assets have been released under CC0 1.0 Universal.

The full legal text is `LICENSE.ASSETS.md` beside it. Section D says that they make no claim over what comes out of it either. CC0 asks for no credit. We name them all the same.
Their program is AGPL. We did not run it and nothing of it is in here.
