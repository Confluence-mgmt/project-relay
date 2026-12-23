python3 -m pip install --break-system-packages --quiet numpy==2.5.3 pillow scipy 2>&1 | tail -1
K=Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs
cat > /tmp/m.py <<'P'
import subprocess,sys,re
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import shutil,tempfile
K="Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs"
A="Tools/animation/";X="Tools/effects/"
M=[("base",K,"public","public"),
("windup7",K,"windupTicks: 6","windupTicks: 7"),("q first6",K,"firstTick: 5,","firstTick: 6,"),("q every8",K,"everyTicks: 9","everyTicks: 8"),("q count3",K,"count: 4","count: 3"),("cross47",K,"firstTick: 48","firstTick: 47"),
("q control60",K,"controlTick: 57","controlTick: 60"),("r control50",K,"controlTick: 45","controlTick: 50"),("release20",K,"releaseTick: 27","releaseTick: 20"),
("cross reach 3.0",K,"rangeMm: 3_200","rangeMm: 3_000"),("cross half 35",K,"damage: 200, rangeMm: 3_200, halfAngleDegrees: 40","damage: 200, rangeMm: 3_200, halfAngleDegrees: 35"),
("q strikes range 2.4",K,"rangeMm: 2_800","rangeMm: 2_400"),("guard half 50",K,"windowTicks: 6, halfAngleDegrees: 60","windowTicks: 6, halfAngleDegrees: 50"),("guard window 9",K,"windowTicks: 6","windowTicks: 9"),
("dash ticks 10",K,"firstTick: 0, ticks: 7","firstTick: 0, ticks: 10"),("r slide 10",K,"firstTick: 6, ticks: 18","firstTick: 10, ticks: 18"),("buff 150",K,"buffTicks: 210","buffTicks: 150"),
("shot speed",K,"18_000","16_000"),("shot width",K,"widthMm: 2_500","widthMm: 2_000"),("basic range 2.5",K,"rangeMm: 2_000, period","rangeMm: 2_500, period"),
("far hit late",A+"clips/jinwoo_basic_r_far.toml","at = 6\npose = \"strike\"","at = 7\npose = \"strike\""),
("far foot moves",A+"clips/jinwoo_basic_r_far.toml","foot_r = [0.27, -0.36, 0, -6, 66]","foot_r = [0.27, -0.30, 0, -6, 66]"),
("fan table bigger",X+"jinwoo.toml","size = [3.36, 4.70]","size = [3.60, 5.04]"),("fan half45",X+"sheets.py","half=40","half=45")]
def run(m):
    n,f,a,b=m; d=Path(tempfile.mkdtemp())/"r"; shutil.copytree(".",d,ignore=shutil.ignore_patterns(".git","bin","obj")); p=d/f; s=p.read_text()
    if a not in s: return n+": NOT APPLIED"
    p.write_text(s.replace(a,b) if "foot" in n else s.replace(a,b,1)); o=[]
    for t in ("animation","effects"):
        r=subprocess.run([sys.executable,"-m","unittest","discover",f"Tools/{t}/tests"],cwd=d,capture_output=True,text=True)
        o+= [f"{t}: "+(",".join(x.split()[1] for x in r.stderr.splitlines() if x.startswith(("FAIL:","ERROR:"))) or "ok")]
    return n+": "+" | ".join(o)
with ThreadPoolExecutor(4) as e:
    for r in e.map(run,M): print(r,flush=True)
P
python3 /tmp/m.py
