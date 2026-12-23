#!/usr/bin/env python3
"""Makes Jinwoo's files for the game from his sources. Unity then has nothing to import but pictures.
  bake.py body <folder with hero.fbx and its pictures>     body.bytes and the three pictures of his skin. Needs Blender (Tools/animation/setup.sh)
  bake.py dragon                                           dragon.bytes: the beast of Dragon Kick, stretched out, from Tools/effects/dragon.py
  bake.py moves                                            moves.bytes: every pose of every clip, 60 a second, straight from the solver. Needs numpy
  bake.py check <folder>                                   whether body.bytes and his pictures were made from what is in that folder
  bake.py effects                                          effects.png, one sheet with all sheets of Tools/effects, and JinwooEffects.cs, the timing table
Run it again after a change of a clip, of jinwoo.toml or of sheets.py. Tools/effects/tests/test_unity.py says when that was forgotten.

Why not the FBX files: a pose we work out ourselves can be asked for at any moment, mixed and tested without Unity, and no import setting can turn a bone.
In the solver every bone turns from the rest pose, so in the game every bone rests straight and the place of a corner is: place of the bone + turn x (corner - joint).
The solver has x to his right, y forward, z up. Unity has y up and z forward: swap the two. Blender shows the side
from which the corners of a triangle go against the clock, Unity the one from which they go with it, so their order is turned round."""
import hashlib, io, json, struct, subprocess, sys, tomllib
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent; TOOLS = HERE.parent; GAME = HERE.parents[1]/"Game/Assets/Relay"; OUT = GAME/"Resources/Heroes/Jinwoo"; TABLE = GAME/"Runtime/Heroes/JinwooEffects.cs"
for p in ("animation", "effects"): sys.path.insert(0, str(TOOLS/p))
NOTE = HERE/"made-from.json"
def note(**new): n = json.loads(NOTE.read_text()) if NOTE.exists() else {}; n.update(new); NOTE.write_text(json.dumps(n, indent=1, sort_keys=True)+"\n")
def digest(path): return hashlib.sha256(Path(path).read_bytes()).hexdigest()[:16]
def text(s): b = s.encode(); return struct.pack("B", len(b))+b
def swap(a): return np.asarray(a)[..., [0, 2, 1]]


SOURCES = ("hero.fbx", "colour.png", "normal.png", "mask.png", "hair.png"); SKIN = ("Colour", "Relief", "Metal", "HairColour")
# ---- his body --------------------------------------------------------------------------------------------------------------------
def body(folder):
    from PIL import Image
    from relay_anim import body as B
    from relay_anim.rig import Rig
    folder, rig = Path(folder), Rig(); tmp = Path("/tmp/relay-bake-body.npz"); OUT.mkdir(parents=True, exist_ok=True)
    r = subprocess.run([str(B.HOME/"venv/bin/python"), str(HERE/"body_blender.py"), str(folder/"hero.fbx"), str(tmp)], capture_output=True, text=True)
    if r.returncode or not tmp.exists(): raise SystemExit(r.stderr[-2000:])
    Z = np.load(tmp); low = [n.lower() for n in rig.names]; rows, parts, base = [], [], 0
    for m in ("hero", "hair"):
        g = lambda k: Z[f"{m}_{k}"]; of = g("of"); bone = np.array([low.index(n.lower()) for n in g("groups").tolist()])
        nor = g("n"); nor = np.where(np.linalg.norm(nor, axis=1, keepdims=True) > .5, nor, [0., 0., 1.])          # a few corners belong to no real triangle
        assert max(np.ptp(nor[of == k], 0).max() for k in range(0, of.max(), 97)) < .05, "the body has hard edges: the skin of light would tear there"
        w = np.round(g("w")*255).astype(int); w[:, 0] += 255-w.sum(1)
        row = np.concatenate([swap(g("at"))[of], swap(nor), swap(g("t")), -g("sign")[:, None], g("uv"), bone[g("b")][of]*(w[of] > 0), w[of]], 1)
        _, first, back = np.unique(np.round(row, 3), axis=0, return_index=True, return_inverse=True); rows.append(row[first]); parts.append(back.reshape(-1)[g("tri")[:, ::-1]]+base); base += len(first)
    V = np.concatenate(rows); assert base < 65535; s16 = lambda a: np.round(np.clip(a, -1, 1)*32767).astype("<i2").tobytes()
    head = np.array([rig.head[n] for n in rig.names]); f = io.BytesIO(); f.write(b"RBD1"+struct.pack("<ii", len(rig.names), len(V)))
    for n in rig.names: f.write(text(n)+struct.pack("<h3f", rig.names.index(rig.parent[n]) if rig.parent[n] else -1, *swap(rig.head[n])))
    for s in "lr": f.write(struct.pack("<h3f", rig.names.index("hand_"+s), *swap(rig.hand[s]*B.SET.get("knuckles", .13))))
    f.write(V[:, :3].astype("<f4").tobytes()+s16(V[:, 3:6])+s16(V[:, 6:10])+V[:, 10:12].astype("<f4").tobytes()+V[:, 12:16].astype("u1").tobytes()+V[:, 16:20].astype("u1").tobytes())
    for t in parts: f.write(struct.pack("<i", t.size)+t.astype("<u2").tobytes())
    (OUT/"body.bytes").write_bytes(f.getvalue())
    for a, b in (("colour", "Colour"), ("normal", "Relief"), ("hair", "HairColour")): Image.open(folder/f"{a}.png").save(OUT/f"{b}.png", compress_level=9)
    q = np.asarray(Image.open(folder/"mask.png").convert("RGB")); metal = np.zeros((*q.shape[:2], 4), "u1"); metal[..., 0] = q[..., 0]; metal[..., 3] = 255-q[..., 1]; Image.fromarray(metal, "RGBA").save(OUT/"Metal.png", compress_level=9)
    note(body=digest(OUT/"body.bytes"), source={f: digest(folder/f) for f in SOURCES}, pictures={f: digest(OUT/f"{f}.png") for f in SKIN}); print(len(V), "corners", [t.size//3 for t in parts], "triangles", len(f.getvalue()), "bytes")


# ---- his moves -------------------------------------------------------------------------------------------------------------------
def moves():
    import anim
    from relay_anim import clip as C
    from relay_anim.deliver import label
    from relay_anim.m3 import quat
    R = C.RIG; f = io.BytesIO(); f.write(b"RMV1"+struct.pack("<ii", len(R.names), len(anim.ALL))+b"".join(text(n) for n in R.names)); made = {}
    for name in anim.ALL:
        c = anim.load(name); F = c.frames(2); l = label(name).replace("jinwoo_", ""); made[l] = C.fingerprint(F); f.write(text(l)+struct.pack("<ii?f", c.ticks, len(F), bool(c.loop), np.linalg.norm(c.go)*30)+struct.pack("B", len(c.hits))+b"".join(struct.pack("<f?", h, s == "r") for h, s in zip(c.hits, c.src.get("hands", ""))))
        q = np.array([[quat((x["D"][R.parent[n]].T if R.parent[n] else np.eye(3)) @ x["D"][n]) for n in R.names] for x in F])            # w x y z, to the parent
        for k in range(1, len(q)): q[k] *= np.where((q[k]*q[k-1]).sum(-1, keepdims=True) < 0, -1, 1)
        q = np.stack([-q[..., 1], -q[..., 3], -q[..., 2], q[..., 0]], -1)         # Unity: x y z w, y and z swapped, and mirrored, so it turns the other way
        f.write(swap([x["P"]["pelvis"] for x in F]).astype("<f4").tobytes()+np.round(q*32767).astype("<i2").tobytes())
        print(l, c.ticks, len(F), flush=True)
    OUT.mkdir(parents=True, exist_ok=True); (OUT/"moves.bytes").write_bytes(f.getvalue()); note(clips=made, moves=digest(OUT/"moves.bytes")); print(len(f.getvalue()), "bytes")


# ---- his effects -----------------------------------------------------------------------------------------------------------------
SIDE, PAD = 4096, 8
MOVES = ("basic_right", "basic_left", "q", "w", "e", "r", "stun", "death", "victory")          # as in Move of the game, in its order
def shade(t, n=64):
    """The soft round shadow under him while he is in the air."""
    y, x = np.mgrid[-1:1:n*1j, -1:1:n*1j]; a = np.clip(1.15-np.hypot(x, y), 0, 1)**.8*.85*(np.hypot(x, y) < 1); return np.dstack([a*0, a*0, a*0, a])
def pictures():
    import sheets
    return dict({n: x for n, x in sheets.SHEETS.items() if n != "bolt"}, shade=(shade, 1, 1, False))
def frames(name):
    import sheets
    return [shade(0)] if name == "shade" else sheets.frames(name)
def layout(names):
    """Where every picture of every sheet lies in the one big picture, tallest first, row after row."""
    cells = [(n, i) for n in names for i in range(pictures()[n][1])]; size = {n: frames(n)[0].shape[:2] for n in names}; at, x, y, high = {}, 0, 0, 0
    for n, i in sorted(cells, key=lambda c: (-size[c[0]][0], -size[c[0]][1], names.index(c[0]), c[1])):
        h, w = size[n]
        if x+w+2*PAD > SIDE: x, y, high = 0, y+high, 0
        at[n, i] = (x+PAD, y+PAD, w, h); x += w+2*PAD; high = max(high, h+2*PAD)
    if y+high > SIDE: raise SystemExit(f"the effects need {y+high} rows, the picture has {SIDE}")
    return at


def table():
    """The C# table. Sorted and printed the same way every time, so a test can compare it."""
    T = tomllib.loads((TOOLS/"effects/jinwoo.toml").read_text()); names = list(pictures()); at = layout(names); num = lambda x: f"{float(x):.6g}f"; many = lambda a: ", ".join(num(x) for x in a); upper = lambda s: s.title().replace("_", "")
    o = ["// Made by Tools/unity/bake.py from Tools/effects/jinwoo.toml and sheets.py. Do not change it here.", "using UnityEngine;", "", "namespace Relay.Game", "{", "    /// <summary>What plays when: Jinwoo's timing table, and where every picture lies in effects.png. The words are explained in Tools/effects.</summary>",
         "    public static class JinwooEffects", "    {", f"        public enum Sheet {{ {', '.join(upper(n) for n in names)} }}", "", "        /// <summary>Of each sheet: how many pictures, and where they lie (left, bottom, right, top).</summary>", "        public static readonly Rect4[][] Cells =", "        {"]
    for n in names:
        o += [f"            new[] // {n}", "            {"]+[f"                new Rect4({many([(x+.5)/SIDE, 1-(y+h-.5)/SIDE, (x+w-.5)/SIDE, 1-(y+.5)/SIDE])})," for x, y, w, h in (at[n, i] for i in range(pictures()[n][1]))]+["            },"]
    o += ["        };", ""]
    for move, rows in T.items():
        if not isinstance(rows, list): continue
        o += [f"        public static readonly EffectRow[] {upper(move)} =", "        {"]
        for r in rows:
            a = [f"at: {num(r['at'])}"]
            if "sparks" in r:
                s = r["sparks"]; a += [f"sheet: Sheet.{upper(s.get('sheet', 'streak'))}", f"life: {num(s['life'][1])}", f"plane: Plane.Sparks"]; a += [f"sparks: new SparkRule({s['count']}, {many([*s['speed'], s['spread'], *s['life'], *s['size']])})"]
            else: a += [f"sheet: Sheet.{upper(r['sheet'])}", f"life: {num(r['life'])}", f"plane: Plane.{upper(r['plane'])}", f"width: {num(r['size'][0])}", f"height: {num(r['size'][1])}"]
            if "place" in r: a.append("place: new Vector3({}, {}, {})".format(num(r["place"][0]), num(r["place"][2]), num(r["place"][1])))
            for k in ("grow", "fade"):
                if k in r: a.append(f"{k}0: {num(r[k][0])}, {k}1: {num(r[k][1])}")
            for k in ("rise", "beyond", "fps", "again"):
                if k in r: a.append(f"{k}: {num(r[k])}")
            if r.get("origin") == "left": a.append("fromLeft: true")
            for k in ("bridge", "follow", "span", "flip"):
                if r.get(k): a.append(f"{k}: true")
            if r.get("hold"): a.append("held: true")
            if r.get("layer") == "under": a.append("under: true")
            unknown = set(r)-{"at", "sheet", "life", "plane", "size", "place", "grow", "fade", "rise", "beyond", "origin", "bridge", "follow", "span", "flip", "hold", "fps", "again", "layer", "sparks", "light"}
            if unknown: raise SystemExit(f"{move}: the game does not know {unknown}")
            o.append(f"            new EffectRow({', '.join(a)}),")
        o += ["        };", ""]
    curve = lambda k, n: o.append(f"        public static readonly float[] {n} = {{ {many(x for p in k for x in p)} }};")
    o.append("        // Curves: tick, strength, tick, strength and so on.")
    for g in ("aura", "flames"): [curve(k, upper(g)+upper(m)) for m, k in T[g].items() if isinstance(k, list) and isinstance(k[0], list)]
    o.append("")
    for g in ("look", "trail", "step", "ghosts", "dragon", "flames", "aura", "daze"):
        for k, x in T[g].items():
            if isinstance(x, (int, float)): o.append(f"        public const float {upper(g)}{upper(k)} = {num(x)};")
            elif isinstance(x, list) and not isinstance(x[0], (list, str)): o.append(f"        public static readonly float[] {upper(g)}{upper(k)} = {{ {many(x)} }};")
    quoted = lambda a: "new[] { "+", ".join(f'"{x}"' for x in a)+" }"; feet = {}
    for move, bone, a, b, wide in T["trail"]["foot"]: feet.setdefault(move, []).append(f'new FootTrail("{bone}", {num(a)}, {num(b)}, {num(wide)})')
    o += [f"        public static readonly float[] Power{upper(k)} = {upper(k)}{upper(T['power'][k])};" for k in ("aura", "flames")]
    o += [f"        public const string {upper(k)} = \"{T['moves'][k]}\";" for k in ("idle", "run")]+["", "        /// <summary>By <see cref=\"Move\"/>.</summary>", "        public static readonly MoveDef[] Moves =", "        {"]
    for name in MOVES:
        m = dict(T["moves"][name]); a = [f"clips: {quoted(m.pop('clips'))}", f"blend: {num(m.pop('blend'))}"]
        for k in ("ways", "walk"):
            if k in m: a.append(f"{k}: {quoted(m.pop(k))}")
        for k in ("hold", "shake", "lower"):
            if k in m: a.append(f'{k}: "{m.pop(k)}"')
        for k in ("rows", "hit", "last", "parry"):
            if k in m: a.append(f"{k}: {upper(m.pop(k))}")
        for k in ("aura", "flames"):
            if k in m: a.append(f"{k}: {upper(k)}{upper(m.pop(k))}")
        if "free" in m: a.append(f"free: {num(m.pop('free'))}")
        for k in ("legs", "turns", "stays", "ghosts", "heavy"):
            if m.pop(k, False): a.append(f"{k}: true")
        clip = tomllib.loads((TOOLS/f"animation/clips/jinwoo_{T['moves'][name]['clips'][0]}.toml").read_text())
        if "strike" in clip: a.append(f"marks: new[] {{ {many([clip['rise'], clip['strike'], clip['free']])} }}")          # which moment of the clip is which
        if name in feet: a.append(f"feet: new[] {{ {', '.join(feet[name])} }}")
        if m: raise SystemExit(f"moves.{name}: the game does not know {set(m)}")
        o.append(f"            new MoveDef({', '.join(a)}),")
    if set(T["moves"])-{"idle", "run"} != set(MOVES): raise SystemExit("the game knows these moves: "+", ".join(MOVES))
    o += ["        };", "    }", "}", ""]; return "\n".join(o)

def effects():
    import sheets
    from PIL import Image
    names = list(pictures()); at = layout(names); big = np.zeros((SIDE, SIDE, 4), "u1")
    for n in names:
        for i, f in enumerate(frames(n)):
            x, y, w, h = at[n, i]; a = (sheets.for_unity(f)*255+.5).astype("u1"); big[y-PAD:y+h+PAD, x-PAD:x+w+PAD] = np.pad(a, ((PAD, PAD), (PAD, PAD), (0, 0)), mode="edge")
    OUT.mkdir(parents=True, exist_ok=True); Image.fromarray(big, "RGBA").save(OUT/"Effects.png", compress_level=9); TABLE.parent.mkdir(parents=True, exist_ok=True); TABLE.write_text(table()); note(sheets=digest(TOOLS/"effects/sheets.py"), effects=digest(OUT/"Effects.png")); print((OUT/"Effects.png").stat().st_size, "bytes")


# ---- the dragon of his kick --------------------------------------------------------------------------------------------------------
def dragon():
    """Stretched out along +z at rest. Each point knows how far down the body it sits, 0 at the neck and 1 at the end of the tail, or -1 when it belongs to the head and
    does not bend. Its place is left, up and ahead of that. The game bends it along the way its head has flown."""
    import dragon as D
    long = 1.55+D.LENGTH+2; high = 3.; P, F, C = D.build(D.Way([(x, 0, high) for x in np.linspace(-2, long, 200)]), long+1., 0., wave=0.); neck = long-2.55          # high: what is near the ground has no colour
    parts = np.cumsum([len(D.head()[0]), 252, 460*44, 50*27, 66*27, 2*52]); assert len(P)-parts[-1] == 2*6*18*12, "the dragon is put together in another way now"
    # Mane, back blades and whiskers are flat, and turned to the camera for a dragon that flies to the right. In the game it flies any way it likes. So they get
    # both sides, and the back blades, which would be seen from the edge, a second blade across the first.
    sheets = F[(F[:, 0] >= parts[2]) & (F[:, 0] < parts[5])]; one = P[parts[2]:parts[3]].reshape(-1, 3, 9, 3); mid = one[:, 1]; ahead = mid[:, -1:]-mid[:, :1]; ahead = ahead/np.linalg.norm(ahead, axis=-1, keepdims=True)
    side = np.cross(ahead, one[:, 2]-mid); cross = F[(F[:, 0] >= parts[2]) & (F[:, 0] < parts[3])]-parts[2]+len(P)
    P = np.concatenate([P, np.stack([mid-side, mid, mid+side], 1).reshape(-1, 3)]); C = np.concatenate([C, C[parts[2]:parts[3]]]); F = np.concatenate([F, sheets[:, ::-1], cross, cross[:, ::-1]])
    i = np.arange(len(P)); stiff = (i < parts[1]) | ((i >= parts[3]) & (i < parts[5])); down = np.clip((neck-P[:, 0])/D.LENGTH, 0, 1); rest = np.where(stiff, neck+.42, neck-down*D.LENGTH)
    local = np.stack([-P[:, 1], P[:, 2]-high, P[:, 0]-rest, np.where(stiff, -1, down)], -1)          # right, up, ahead: he looks along +x here, so his left is +y
    assert len(P) < 65535; f = b"RDR1"+struct.pack("<iif", len(P), F.size, D.LENGTH)+np.round(local, 4).astype("<f4").tobytes()+np.round(np.clip(C, 0, 1)*255).astype("u1").tobytes()+F[:, ::-1].astype("<u2").tobytes()
    (OUT/"dragon.bytes").write_bytes(f); note(dragon=digest(OUT/"dragon.bytes"), beast=digest(TOOLS/"effects/dragon.py")); print(len(P), "points", len(F), "triangles", len(f), "bytes")


if __name__ == "__main__":
    a = sys.argv[1:] or [""]
    if a[0] == "body": body(a[1])
    elif a[0] == "check":
        old = [f for f in SOURCES if digest(Path(a[1])/f) != json.loads(NOTE.read_text())["source"][f]]; print("changed since the game's files were made: "+", ".join(old) if old else "the game has this body"); sys.exit(bool(old))
    elif a[0] == "moves": moves()
    elif a[0] == "effects": effects()
    elif a[0] == "dragon": dragon()
    else: raise SystemExit(__doc__)
