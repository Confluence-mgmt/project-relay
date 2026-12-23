"""Who gets how many triangles. Plain numbers, no Blender, so tests can ask it. gamemesh.py asks it once per hero."""
GROUPS = {"skin": 4900, "hair": 350, "gi": 3600, "crimson": 2300, "metal": 4600, "other": 1200}          # plus the hair cards. The gate stops a hero at 25,000

def plain(name): return name.split(".")[0]                                                               # Blender numbers pieces of one name: lace, lace.001
def groups(own=None):
    """The shared budget with a hero's own numbers (paint.BUDGET) laid over it."""
    for g, n in (own or {}).items():
        if g not in GROUPS: raise ValueError(f"paint.BUDGET: there is no group '{g}'. The groups are {', '.join(GROUPS)}")
        if not n > 0: raise ValueError(f"paint.BUDGET: '{g}' is {n}, it must be more than 0")
    return GROUPS | (own or {})
def shares(pieces, budget, more=None):
    """How many triangles each piece may keep. pieces: (name, group, area). A group's budget is divided by area, small pieces a little better off. more (paint.MORE)
    counts a piece as that many times its area: it takes from the others of its group and from nobody else. Never under 8."""
    more = more or {}; here = {plain(n) for n, _, _ in pieces}
    for n, x in more.items():
        if n not in here: raise ValueError(f"paint.MORE: this hero has no piece '{n}'. The pieces are {', '.join(sorted(here))}")
        if not x > 0: raise ValueError(f"paint.MORE: '{n}' is {x}, it must be more than 0")
    size = [(a * more.get(plain(n), 1)) ** .62 for n, _, a in pieces]; whole = {g: sum(s for s, (_, k, _) in zip(size, pieces) if k == g) for g in budget}
    return [max(8, budget[g] * s / whole[g]) for s, (_, g, _) in zip(size, pieces)]
