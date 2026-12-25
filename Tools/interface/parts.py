"""Cuts the drawings into the parts that the pen of the game draws with (docs/design/SCREEN-IN-UNITY.md).   python3 parts.py <folder with the pieces> <out folder>
Writes a picture for each part, twice as large as at 1080 lines, and parts.csv: name, pad (how far the shadow hangs out), and what never stretches on the left, top, right and bottom.
The way of cutting is that of T-147. Whatever is blue or red because of a team comes in light grey: the pen gives it the colour."""
import sys
from pathlib import Path
import numpy as np, cv2
from PIL import Image
from relief import Relief, K
def twice(s, shadow=8, **k):
    """Relief.picture works twice as fine and makes it smaller at the end. Here it stays large."""
    c = s.light(**k); a = s.A[..., None]; q = cv2.GaussianBlur(cv2.copyMakeBorder(s.A, 40, 40, 40, 40, cv2.BORDER_CONSTANT), (0, 0), shadow*K/2)[40:-40, 40:-40][..., None]*.75 if shadow else a*0
    al = np.clip(a+q*(1-a), 0, 1); rgb = np.where(al > 0, c*a/np.maximum(al, 1e-4), 0); return Image.fromarray((np.clip(np.concatenate([rgb, al], -1), 0, 1)*255+.5).astype("u1"), "RGBA")
Relief.picture = twice
import fight, finish, pieces as p, shop, smallmap  # noqa: E402  after the change above
SPECS = "iron_body killing_blow vanguard warrior hunter longbow".split()
UPGRADES = "no_escape next_ mountain reversal shieldsplitter relentless war_cry unbreakable twin_arrow blood_trail nail eagle_eye".split()
SIGNS = dict(ad=15, ap=15, armor=15, mr=15, crit=15, haste=15, move=15, health=16, life=16, swords=22, farm=17, skull=20, gate=21, anvil=34, home=20, lock=24, find=17, undo=18, cross=14, arrow=18, bot=50, all=17) | {"as": 15}
GREY = (222, 224, 228)
def what_a_window_never_draws(im, f):
    """The first thing a painter lays down, and nothing after it."""
    class Stop(Exception): pass
    got = []; keep = fight.lay
    def lay(_, pic, at, alpha=1.): got.append(pic); raise Stop
    fight.lay = lay
    try: f(im)
    except Stop: pass
    finally: fight.lay = keep
    return got[0]
def light(im, colour=GREY): a = np.asarray(im.convert("RGBA"), "f4").copy(); l = a[..., :3].max(-1, keepdims=True); a[..., :3] = l/max(1., l.max())*np.array(colour); return Image.fromarray(a.astype("u1"), "RGBA")
def every(here):
    """name, picture, pad, (left, top, right, bottom)"""
    here = Path(here); whole = (0, 0, 0, 0); all4 = lambda n: (n, n, n, n)
    yield "console", what_a_window_never_draws(Image.new("RGBA", (1920, 1080)), lambda im: fight.console(im, {}, {})).crop((0, 0, 920*2, 224*2)), 0, whole
    for size, rim, wide, cut in ((70, "brass", 4, 7), (70, "steel", 4, 7), (44, "steel", 4, 5), (46, "steel", 3, 5), (46, "brass", 3, 5)): yield f"slot-{size}-{rim}", p.slot(size, rim, None, wide, cut), 10, whole
    for d, m, w in ((32, "brass", 3), (32, "ember", 3), (50, "steel", 5), (40, "steel", 3)): r = p.ring(d, m, w); yield f"ring-{d}-{m}", r, (r.width/2-d)/2, whole
    r = p.ring(40, "steel", 3, GREY); yield "ring-40-team", light(r), (r.width/2-40)/2, whole
    for r0 in (17, 14, 9): b = p.badge(r0); yield f"badge-{r0}-brass", b, (b.width/2-2*r0)/2, whole
    yield "key-lit", p.keycap(21, 21, True), 8, all4(6); yield "key-off", p.keycap(21, 21, False), 8, all4(6)
    for k, kind in (("ember", "ember"), ("steel", "steel"), ("off", "off")): yield f"button-{k}", p.button(110, 40, kind), 14, all4(12)
    yield "button-outline", p.outline(110, 34), 14, all4(12)
    yield "frame-window", p.panel(122, 122, "dark", cut=16, corner=46, lift=9, inlay=5., seed=51), 14, all4(52); yield "frame-card", p.panel(120, 84, "dark", cut=8, lift=6, seed=91), 14, all4(18); yield "frame-plain", p.panel(90, 40, "dark", cut=6, trim=False, lift=4, seed=36), 14, all4(12); yield "frame-hollow", p.panel(90, 60, "hollow", cut=7, lift=5, seed=45), 14, all4(14)
    yield "coin", p.coin(24), 4, whole; yield "tick", shop.tick.__wrapped__().resize((40, 40), Image.LANCZOS), 0, whole
    for s, n in SIGNS.items(): yield f"sign-{s}", p.sign(s, n, "steel" if s in ("lock", "bot", "gate") else "brass"), 4, whole
    for n, core in (("gate", False), ("core", True)): g = fight.tower(True, core); yield f"map-{n}", light(g.resize((g.width*2, g.height*2), Image.LANCZOS)), 0, whole
    yield "map-ground", smallmap.picture(360, 200).convert("RGBA"), 0, whole
    got = {f.stem: Image.open(f) for f in sorted((here/"icons").glob("*.png"))}; small = lambda im, n=144: im.convert("RGBA").resize((n, n), Image.LANCZOS)
    for n, im in got.items():
        head, _, tail = n.rpartition("_"); name = n if n.startswith(("portrait-", "ability-")) else f"ability-{head}-{tail}" if tail in tuple("qwer") and head in ("jinwoo", "braum", "kite", "sable", "vex", "mira") else f"spec-{n}" if n in SPECS else f"upgrade-{n.strip('_')}" if n in UPGRADES else f"icon-{n}"
        yield name, small(im, 232 if n.startswith("portrait-") else 144), 0, whole
if __name__ == "__main__":
    out = Path(sys.argv[2]); out.mkdir(parents=True, exist_ok=True); lines = []
    for name, im, pad, keep in every(sys.argv[1]): im.convert("RGBA").save(out/f"{name}.png"); lines.append(",".join(str(v) for v in (name, pad, *keep)))
    (out/"parts.csv").write_text("name,pad,left,top,right,bottom\n"+"\n".join(lines)+"\n"); print("PARTS", len(lines))
