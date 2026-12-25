python3 -m pip install --break-system-packages -q numpy==2.5.3 pillow 2>&1|tail -1
cat > /tmp/w.py <<'X'
import sys; sys.path.insert(0,"Tools/animation/kite")
import judge, motion as M
for turn in (15,6):
    M.RULES['turn']=turn
    for n in sys.argv[1:] or ['kite_w']+[f'kite_w_walk@{d}' for d in M.DIRS]:
        c=M.load(n); b,x=judge.run(c); print(turn,n,c.ticks,b,x,flush=True)
X
python3 /tmp/w.py; time python3 -m unittest discover Tools/animation/kite/tests 2>&1 | tail -30
sed -i 's/windowTicks: 6,/windowTicks: 15,/' Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs
time python3 -m unittest discover Tools/animation/kite/tests 2>&1 | tail -30
