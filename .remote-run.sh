python3 -m pip install --break-system-packages --quiet numpy==2.5.3 scipy
T="python3 -m unittest discover Tools/sound/tests"
$T 2>&1 | tail -3
b() { say=$1; shift; "$@"; if $T >/tmp/o 2>&1; then echo "NOT CAUGHT: $say"; else echo "caught: $say ($(grep -E '^(FAIL|ERROR)' /tmp/o | head -1))"; fi; git checkout -q -- Tools Game; }
w() { python3 - "$@" <<'P'
import sys; sys.path.insert(0,'Tools/sound'); import dsp, numpy as np, hashlib, json
what,name=sys.argv[1:3]; p=f'Tools/sound/made/{name}.wav'; x=dsp.wav(p)
x={'late':lambda:np.concatenate([np.zeros(960),x]),'quiet':lambda:x*.7,'other':lambda:dsp.wav(f'Tools/sound/made/{sys.argv[3]}.wav')}[what](); dsp.save(x,p)
j='Tools/sound/made/sources.json'; d=json.load(open(j)); d[name+'.wav']['sha256']=hashlib.sha256(open(p,'rb').read()).hexdigest(); json.dump(d,open(j,'w'))
P
}
b "blow 20 ms late" w late basic_hit_2
b "3 dB quieter" w quiet jab_3
b "the same take twice" w other minion_hit_2 minion_hit_1
b "a punch in place of the steel" w other perfect_1 basic_hit_1
b "file missing" rm Tools/sound/made/stun_1.wav
b "file nobody listed" cp Tools/sound/made/stun_1.wav Tools/sound/made/extra.wav; rm -f Tools/sound/made/extra.wav
b "source without its maker's words" sed -i 's/^says_licence.*/says_licence = ""/' Tools/sound/sources.toml
b "recording not listed" sed -i 's/^\[files.gong_fff\]/[files.gong_x]/' Tools/sound/sources.toml
b "rules move the last blow of Q" sed -i 's/firstTick: 48/firstTick: 46/' Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs
b "rules move the kick" sed -i 's/releaseTick: 12/releaseTick: 14/' Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs
b "clip moves the knees" sed -i 's/^at = 14$/at = 16/' Tools/animation/clips/jinwoo_death.toml
b "others as loud as me" sed -i 's/^other_hero = .*/other_hero = 0.0/' Tools/sound/sounds.toml
