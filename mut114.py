
import subprocess
P='Game/Assets/Relay/Runtime/Settings/SettingsPlaces.cs'
M=[('no least','Mathf.Max(LeastUnit, HudPen.ScaleOf(view) * percent / 100f)','HudPen.ScaleOf(view) * percent / 100f'),
('least too large','LeastUnit = 10f / 15f','LeastUnit = 0.9f'),
('no limit by the screen','(area.height / (Height','(9f * area.height / (Height') if False else ('no limit by the screen','area.height / (Height + 2f * Margin)','9f'),
('old key box','KeyBox = 116f','KeyBox = 112f'),
('old presets','Content + KeysLike + preset * 204f, PresetTop, 200f','Content + KeyName + preset * 184f, PresetTop, 180f'),
('old name of presets','KeysLike = 104f','KeysLike = 80f'),
('presets overlap','preset * 204f','preset * 190f'),
('click elsewhere','if (Preset(i).Contains(at))','if (Preset(i).Contains(new Vector2(at.x - 10f, at.y)))'),
]
for n,a,b in M:
    s=open(P).read()
    if s.count(a)!=1: print('BAD',n,s.count(a)); continue
    open(P,'w').write(s.replace(a,b))
    r=subprocess.run(['dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','-v','n','--filter','FullyQualifiedName~SettingsWindowTests&FullyQualifiedName!~ZReview'],capture_output=True,text=True)
    o=r.stdout+r.stderr
    print(n,'->','BUILD' if 'error CS' in o else 'CAUGHT' if r.returncode else 'SURVIVED',sorted({l.split(' [')[0].strip() for l in o.splitlines() if l.strip().startswith('Failed ')})[:8],flush=True)
    open(P,'w').write(s)
