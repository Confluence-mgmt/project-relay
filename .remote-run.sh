set -x
sudo apt-get update -qq >/dev/null; sudo apt-get install -y -qq ffmpeg libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libxkbcommon0 libsm6 libice6 >/dev/null 2>&1
pip install -q uv 2>&1 | tail -1
git fetch -q --depth 1 https://github.com/Confluence-mgmt/project-relay.git main && git checkout FETCH_HEAD -- Tools/animation
time Tools/animation/setup.sh || exit 1
time Tools/characters/setup.sh || exit 1
PY="$HOME/.cache/relay-animation/venv/bin/python -I"; T=Tools/characters/factory; O=/tmp/o
$PY -m unittest discover Tools/characters/tests 2>&1 | tail -4
time $PY $T/build.py jinwoo /tmp/j.pkl 2>&1 | tail -3
time $PY $T/gamemesh.py /tmp/j.pkl $O 2>&1 | grep -E "STEP|KIND|Error|line" 
cat $O/numbers.json; ls -la $O
echo "== gates with no pictures"; $PY $T/gates.py $O; echo exit $?
$PY $T/show.py $O game $O/game.png 480 300 40 2>&1 | tail -1; $PY $T/show.py $O maskgame $O/maskgame.png 480 300 1 2>&1 | tail -1
echo "== gates full"; $PY $T/gates.py $O; echo exit $?
cat > /tmp/brk.py <<'P'
import sys,json,pickle,shutil,os
sys.path.insert(0,os.path.abspath('Tools/characters'))
import numpy as np
from PIL import Image
from factory import gates
def go(n,f):
    d='/tmp/b';shutil.rmtree(d,ignore_errors=True);shutil.copytree('/tmp/o',d);f(d)
    try: print('BREAK',n,'->',[w for w,_,ok in gates.run(d) if not ok])
    except Exception as e: print('BREAK',n,'-> raises',repr(e))
def num(k,v):
    def f(d): j=json.load(open(d+'/numbers.json'));j[k]=v;json.dump(j,open(d+'/numbers.json','w'))
    return f
for k,v in dict(triangles=26000,materials=3,texture=4096,most_bones_per_point=5,points_without_bone=3,texture_used=.3).items(): go(k,num(k,v))
def col(fn):
    def f(d): a=np.asarray(Image.open(d+'/colour.png').convert('RGB'),float)/255;Image.fromarray((fn(a).clip(0,1)*255).astype('uint8')).save(d+'/colour.png')
    return f
go('flat grey paint',col(lambda a:a*0+.4)); go('black',col(lambda a:a*0)); go('neon',col(lambda a:a*0+[1,.1,.1]))
def bald(d): os.remove(d+'/game.png')
go('no game.png',bald)
def same(d):
    a=np.asarray(Image.open(d+'/game.png').convert('RGB')).copy();a[:]=100;Image.fromarray(a).save(d+'/game.png')
go('hero same as ground',same)
def nan(d):
    sk,X,F,uv,h=pickle.load(open(d+'/game.pkl','rb'));print('weights sum min/max',X[:,3:].sum(1).min(),X[:,3:].sum(1).max(),'nan',np.isnan(X).any());X=X.copy();X[:50,3:]=0;pickle.dump((sk,X,F,uv,h),open(d+'/game.pkl','wb'))
go('50 points lose all bones in the mesh itself',nan)
P
$PY /tmp/brk.py
echo "== a hero without hair cards"
$PY - <<'P'
import sys,os,pickle
sys.path.insert(0,os.path.abspath('Tools/characters'))
sk,p=pickle.load(open('/tmp/j.pkl','rb'));pickle.dump((sk,[q for q in p if q[0]!='lock']),open('/tmp/bald.pkl','wb'))
P
$PY $T/gamemesh.py /tmp/bald.pkl /tmp/bald 2>&1 | grep -E "STEP|Error|line" | tail -6; ls /tmp/bald
exit 0
