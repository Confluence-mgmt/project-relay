export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/b.py <<"EOF"
import subprocess
G='Game/Assets/Relay/Runtime/Sound/SoundSigns.cs'
M=[('facing',' || !cast.IsFacingFinal',''),('Q as ultimate',' || !IsUltimate(book, shot)',''),('own shots','LineUp.TeamOf(shot.SourceId - EntityIds.FirstHero) == me.Team || ',''),('wall','return book.FreeWay(from, way, (int)(along * 1000f)) >= along - BodyMetres;','return true;'),('released',' || session.Picture.Now >= cast.StartTick + shot.ReleaseTick',''),('risen','newest.Tick > seam.RiseTick || ',''),('unseen recall','                else if (!isMine) continue;\n','')]
for name,a,b in M:
    s=open(G).read(); assert s.count(a)==1,name
    open(G,'w').write(s.replace(a,b,1)); o=subprocess.run(['timeout','300','dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','--filter','FullyQualifiedName~WarningSoundTests'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]; x=[l.split('Failed ')[1].split(' [')[0][:60] for l in o.splitlines() if l.startswith('  Failed ')]
    print('COMPILE' if e else 'caught' if x else 'NOT CAUGHT',name,x[:2],(e or [''])[0][-120:],flush=True); open(G,'w').write(s)
EOF
python3 /tmp/b.py
