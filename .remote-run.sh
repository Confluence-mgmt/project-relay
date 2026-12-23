set -u
python3 -m pip install --break-system-packages --quiet numpy==2.5.3 pillow scipy
cat > /tmp/b.py <<'P'
import subprocess,re
from pathlib import Path
K=Path("Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs"); S=Path("Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs")
def run():
    a=subprocess.run("python3 Tools/effects/tests/test_effects.py Table",shell=True,capture_output=True,text=True); b=subprocess.run("python3 Tools/animation/tests/test_animation.py Clips.test_moves_land_when_the_simulation_says",shell=True,capture_output=True,text=True)
    return re.findall(r"(?:FAIL|ERROR): (\w+)",a.stderr+b.stderr)
print("clean",run())
M=[(K,o,o.replace(x,y)) for o,x,ys in [("rangeMm: 2_000, periodTicks","2_000",("1_900","2_100")),("windupTicks: 6","6",("5","7")),("controlTick: 57","57",("56","58")),("rangeMm: 2_800","2_800",("2_700","2_900")),("rangeMm: 3_200","3_200",("3_000","3_400")),
 ("firstTick: 5, count: 4","firstTick: 5",("firstTick: 4","firstTick: 6")),("everyTicks: 9","9",("8","10")),("firstTick: 48","48",("47","49")),("windowTicks: 6","6",("5","7")),("buffTicks: 210","210",("180","240")),("firstTick: 0, ticks: 7","ticks: 7",("ticks: 6","ticks: 8")),("distanceMm: 4_500","4_500",("4_000","5_000")),
 ("firstTick: 6, ticks: 18","firstTick: 6",("firstTick: 5","firstTick: 7")),("firstTick: 6, ticks: 18","18",("17","19")),("releaseTick: 27","27",("26","28")),("controlTick: 45","45",("44","46")),("speedMmPerSec: 18_000","18_000",("17_000","19_000"))] for y in ys]
M+=[(S,"HeroReleaseGraceMm = 2_000","HeroReleaseGraceMm = "+y) for y in ("1_500","2_500")]
for f,o,n in [m for m in M if '2_800' in m[1]]:
    t=f.read_text(); assert t.count(o)==1,(o,t.count(o)); f.write_text(t.replace(o,n)); r=run(); f.write_text(t); print("red  " if r else "GREEN",n,r,flush=True)
P
python3 /tmp/b.py
