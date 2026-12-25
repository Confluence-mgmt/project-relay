# The pictures of the interface

All made here, nothing copied (R104, R129). What stands where and why: `docs/design/SCREEN.md`.

    <blender python> items.py OUT [size] [samples] [name ...]     # the things themselves. About 8 s each. Blender comes from Tools/animation/setup.sh
    python3 finish.py OUT ICONS                                   # paints over them: brush strokes, ground in the colour of the kind
    <blender python> signs.py OUT [size] [samples] [name ...]     # abilities, specs and upgrades, then finish.py as well
    python3 abilities.py HEADS ICONS                              # portraits in oil strokes, and Jinwoo's Q, E and R
    python3 parts.py PIECES OUT                                   # the named parts for the pen of the game, and parts.csv
    python3 lobby.py PIECES OUT [ItemTable.cs]                    # start, room, hero pick, loading, menu, result
    <blender python> shoot.py job.json                            # our heroes, close up or from the game camera. points.py bends them into a pose first
    python3 mock.py PIECES OUT [ItemTable.cs]                     # the full pictures. What PIECES holds stands in the file
    python3 -m unittest discover Tools/interface/tests            # every item of the game has its picture

`relief.py` forges metal from numbers. `pieces.py` makes frames, slots, bars, signs and letters with it. `fight.py`, `shop.py` and `smallmap.py` put whole pictures together, `abilities.py` paints the force round a hero.
Needs numpy, scipy, pillow and opencv-python-headless. The heroes' files are not in the repo.
