cat > /tmp/b.py <<'P'
import subprocess
C='Game/Packages/com.relay.client/Runtime/Client/'; O=C+'OwnHero.cs'
B=[('limit on the new error alone',O,'(Offset() + error).LengthSquared >','error.LengthSquared >'),
('limit is not there',O,'> (long)HopMm * HopMm','> 9_000_000_000L'),
('limit at half a metre',O,'HopMm = 1_300','HopMm = 500'),
('all glide 100 ms',O,'? LongSmoothMs : SmoothMs','? SmoothMs : SmoothMs'),
('all glide 200 ms',O,'? LongSmoothMs : SmoothMs','? LongSmoothMs : LongSmoothMs'),
('long glide from 501',O,'error.LengthSquared >= (long)SnapMm * SnapMm','error.LengthSquared > (long)SnapMm * SnapMm'),
('what was left is dropped',O,'            _slides.Add(new Slide(','            _slides.Clear();\n            _slides.Add(new Slide('),
('what was left stays after a hop',O,'                _slides.Clear();\n                return false;','                return false;'),
('glide not counted',C+'OwnActions.cs','SizeMm >= OwnHero.SnapMm','IsHop'),
('hops not counted',O,'if (isHop) Hops++;',''),
('aims from the picture',O,'_isPaused ? Told.Position : Exact();','Position;'),
('aim without rules',C+'MatchClient.cs',': State.Newest?.Find(HeroId)?.Position;',': null;'),
('no glide at the end',O,'                TryGlide(drawn - Exact());\n',''),
('glide goes on after a return',O,'                _slides.Clear();\n                return null;','                return null;')]
sh=lambda c:subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True).stdout
for n,f,a,b in B: assert open(f).read().count(a)==1,(n,open(f).read().count(a))
for n,f,a,b in B:
    s=open(f).read(); open(f,'w').write(s.replace(a,b))
    o=sh('dotnet build Tests/Relay.Client.Tests --nologo -v quiet -p:Optimize=true -clp:ErrorsOnly')
    if 'error CS' in o: print('NOT BUILT',n,o[-300:],flush=True)
    else:
        o=sh('timeout 300 dotnet test Tests/Relay.Client.Tests --no-build --nologo')
        x=sorted({l.split('[FAIL]')[0].split('Tests.')[-1].strip() for l in o.split('\n') if '[FAIL]' in l})
        print('caught' if x else 'MISSED',n,x[:3],flush=True)
    open(f,'w').write(s)
P
python3 /tmp/b.py
