# Braum's moves

His own layer over the workshop in `Tools/animation`. Nothing shared is changed: `motion.py` chooses his body, adds the axe and the shield as two
controls, and reads every tick from `BraumKit.cs` and his row in `StatTable.cs`.

    python3 Tools/animation/braum/moves.py check                          # every move against the checks. Numpy only
    python3 -m unittest discover Tools/animation/braum/tests              # what the rules say, the moves must do
    python3 Tools/animation/braum/moves.py look braum_q x.jpg 3 6 8       # a few ticks: game camera and close up
    python3 Tools/animation/braum/film.py <folder>                        # the film beside Jinwoo. "sheet" and ticks for single pictures

The pictures need `Tools/animation/setup.sh` and his finished files (`Tools/characters/braum`) in `$RELAY_ANIM_HOME/assets/braum`. After a new body:
`RELAY_ANIM_BODY=Tools/animation/braum/body.toml python3 Tools/animation/anim.py body`.

A clip is written as Jinwoo's are (`Tools/animation/README.md`), with three things more:

- `axe = [turned left, up, rolled]` is where the haft points, `shield` is where the shield looks. Seen from himself, not from his chest.
- `[marks]` says which rule a drawn tick stands for: `strike = { rule = "basic", drawn = 9 }`. When the rules move it, the clip stretches with it.
- `[walk]` in the charge is scaled to the distance in the rules, his steps too.
- `skid = [from, to]` are the ticks in which his feet may slide. Everywhere else 1.3 cm is the limit.
