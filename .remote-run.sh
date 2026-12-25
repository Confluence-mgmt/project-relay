export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/b.py <<"EOF"
import subprocess,sys
B='Game/Assets/Relay/Runtime/Sound/SoundBook.cs';H='Game/Assets/Relay/Runtime/Heroes/HeroStage.cs'
M=[('second press',B,'if (slot == pressed && (isJustPressed || clock - pressedAt < PressSeconds)) return;',''),('old time',B,'            player.Tell(seconds);\n',''),('stuns kept',H,'stunnedUntil[seat] = shownStun[seat] = -1;','stunnedUntil[seat] = -1;'),('click kept for later',B,'            askedCount = 0;\n            if (!isJust','            if (!isJust')]
for name,f,a,b in M:
    s=open(f).read(); assert s.count(a)==1,name
    open(f,'w').write(s.replace(a,b,1)); o=subprocess.run(['timeout','300','dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','--filter','FullyQualifiedName~SoundTests'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]; x=[l.split('Failed ')[1].split(' [')[0][:60] for l in o.splitlines() if l.startswith('  Failed ')]
    print('COMPILE' if e else 'caught' if x else 'NOT CAUGHT',name,x[:2],(e or [''])[0][-120:],flush=True); open(f,'w').write(s)
EOF
python3 /tmp/b.py
