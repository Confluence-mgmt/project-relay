#!/usr/bin/env bash
# deliberate breaks for T-101: does a wrong hit time turn a test red?
python3 -m pip install --break-system-packages --quiet numpy==2.5.3 pillow scipy 2>&1 | tail -1
K=Game/Packages/com.relay.core/Runtime/Sim/Heroes/Braum/BraumKit.cs; D=Tools/animation/braum
t(){ python3 -m unittest discover $D/tests > /tmp/o 2>&1; echo "  moves: $(tail -1 /tmp/o)"; grep -E '^(FAIL|ERROR):' /tmp/o | awk '{print "    "$2}' | sort -u | head -6
     python3 -m unittest discover Tools/effects/braum/tests > /tmp/e 2>&1; echo "  effects: $(tail -1 /tmp/e)"; grep -E '^(FAIL|ERROR):' /tmp/e | awk '{print "    "$2}' | sort -u | head -6; }
m(){ echo "MUT $1"; cp "$2" /tmp/keep; python3 - "$2" "$3" "$4" <<'P' || { echo "  PATTERN MISSING"; return; }
import sys,re
p,o,n=sys.argv[1:]; s=open(p).read(); r,c=re.subn(o,n,s,count=1); assert c==1 and r!=s; open(p,'w').write(r)
P
t; cp /tmp/keep "$2"; }
time (echo BASE; t)
python3 $D/moves.py check | tail -3
# the drawing no longer fits the rule it stands for
m "chop drawn 3 ticks off" $D/clips/braum_basic_chop.toml 'drawn = (\d+)' 'drawn = 6'
m "back drawn 3 ticks off" $D/clips/braum_basic_back.toml 'drawn = (\d+)' 'drawn = 6'
m "sweep drawn 3 ticks off" $D/clips/braum_q.toml 'drawn = (\d+)' 'drawn = 9'
m "charge hangs on a wrong rule" $D/clips/braum_e.toml 'rule = "stop"' 'rule = "go_free"'
m "wall hangs on a wrong rule" $D/clips/braum_r.toml 'rule = "wall"' 'rule = "sweep"'
# the rules move, the moves have to follow without being touched
m "rules: windup 9 to 11" $K 'windupTicks: 9' 'windupTicks: 11'
m "rules: Sweep 6 to 8, free 14" $K 'controlTick: 12,(\s+)strikes: new StrikeDef\(firstTick: 6' 'controlTick: 14,\1strikes: new StrikeDef(firstTick: 8'
m "rules: Shoulder starts on 5, free 19" $K 'controlTick: 17,(\s+)dash: new DashDef\(firstTick: 3' 'controlTick: 19,\1dash: new DashDef(firstTick: 5'
m "rules: Sweep reach 3.2 to 2.4 m" $K 'rangeMm: 3_200' 'rangeMm: 2_400'
m "rules: guard shut after 2 ticks" $K 'windowTicks: 6' 'windowTicks: 2'
# reader falls back on a typed number
m "reader: basic typed as 9 and rules moved" $D/motion.py 'basic=get\(basic, "windupTicks"\)' 'basic=10'
git status --short | head
