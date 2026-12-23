export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/b2.py <<"EOF"
import subprocess
S='Game/Assets/Relay/Runtime/Sound/';B=S+'SoundBook.cs';P=S+'SoundPlayer.cs';H='Game/Assets/Relay/Runtime/Heroes/HeroStage.cs'
M=[('unseen at ear',B,'if (!TryPlace(e.TargetId, out MapPoint place)) return;','if (!TryPlace(e.TargetId, out MapPoint place)) place = ear;'),
('gold of others',B,'told.UnitId == me && told.Tick != lastCoin','told.Tick != lastCoin'),('takedown for anybody',B,'told.OtherId == me && told.UnitId != me','told.UnitId != me'),
('late order not dropped',P,'inSeconds < -LatestSeconds || ',''),('late waiting not dropped',P,'if (now <= order.Moment + LatestSeconds) Begin(order);','Begin(order);'),('long look ahead',P,'Math.Min(frame, LongestFrame)','frame'),
('rank ignored',P,'|| Rank(free) >= def.Rank','|| true'),('stun of nobody',B,'(StatusKind)e.Amount == StatusKind.Stun && ',''),('stun again',H,'if (end <= shown) return;',''),
('old blows',B,'if (IsStale(e.Tick)) return;',''),('old cues',B,'if (isWord && IsStale(stage.Now - cue.Late)) return;',''),('old coins',B,'if (IsStale(told.Tick)) continue;',''),('old smith',B,'if (!IsStale(match.SmithSaid[i].Tick)) Say','Say'),
('time not told',B,'            player.Tell(seconds);\n',''),('turn twice',B,'                pressedAt = -PressSeconds; // this is the answer to it\n                return;','                pressedAt = -PressSeconds;'),('turn waits',B,'            Begin(id, MoveOf(slot), 0);\n',''),('turn when not ready',B,'!now.Own.Buttons[(int)slot].IsReady || ','')]
for name,f,a,b in M:
    s=open(f).read()
    if s.count(a)<1: print('BAD',name,flush=True); continue
    open(f,'w').write(s.replace(a,b,1)); o=subprocess.run(['timeout','300','dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','--filter','FullyQualifiedName~SoundTests'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]; x=[l.split('Failed ')[1].split(' [')[0][:60] for l in o.splitlines() if l.startswith('  Failed ')]
    print('COMPILE' if e else 'caught' if x else 'NOT CAUGHT',name,x[:2],(e or [''])[0][-120:],flush=True); open(f,'w').write(s)
EOF
python3 /tmp/b2.py
