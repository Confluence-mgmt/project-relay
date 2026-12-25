# Kite's moves

Her own layer over the workshop in `Tools/animation`. Nothing shared is changed: `motion.py` chooses her body, adds a bow that bends, gives cape and hair
their weight, and reads every tick from `KiteKit.cs` and her row in `StatTable.cs`.

    python3 Tools/animation/kite/moves.py check                          # every move against the checks. Numpy only
    python3 -m unittest discover Tools/animation/kite/tests              # what the rules say, the moves must do
    python3 Tools/animation/kite/moves.py look kite_q x.jpg 3 6 8        # a few ticks: game camera and close up
    python3 Tools/animation/kite/moves.py body <folder with game.pkl>    # after a new body: writes rig.json
    python3 Tools/animation/kite/film.py <folder>                        # the film beside Jinwoo and Braum. "sheet" and ticks for single pictures

The pictures need `Tools/animation/setup.sh`, opencv and scipy, and her finished files (`Tools/characters/kite`) in `$RELAY_ANIM_HOME/assets/kite`.

A clip is written as Jinwoo's are (`Tools/animation/README.md`), with these controls more:

| Control | Means |
|---|---|
| `bow = [turned left, up, canted]` | Where the arrow points, seen from herself and not from her chest |
| `draw` | Metres the fingers are behind the resting string. The limbs bend until the string reaches them |
| `hold` | 1: the right hand is at the string, wherever the bow is. 0: it goes where `hand_r` says. Between: on its way |
| `snap` | 0: the string is in her fingers. 1: it has left them and stands straight |
| `wind` | How far cape and hair lift from her back |

- `[marks]` says which rule a drawn tick stands for: `shot = { rule = "basic", drawn = 6 }`. When the rules move it, the clip stretches with it.
- `arrow = [gone from, there again]` are the ticks in which no arrow is to be seen, from the shot until she has taken the next one.
- The steps of the vault are scaled to the distance in the rules. `speed = "rules"` lets a clip run as fast as she does.
- `kite_shot_walk@90` and `kite_w_walk@90` are the same arms on running legs, @ says to which side.
- `shots.py` paints her shots for the film from numbers. It is the picture to aim at, not what Unity uses.
