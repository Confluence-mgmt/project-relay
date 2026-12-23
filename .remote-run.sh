export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
cat > /tmp/b2.py <<"EOF"
import subprocess
S='Game/Assets/Relay/Runtime/Sound/';B=S+'SoundBook.cs';P=S+'SoundPlayer.cs';H='Game/Assets/Relay/Runtime/Heroes/HeroStage.cs'
M=[('old blows',B,'if (IsStale(e.Tick)) return;',''),('time not told',B,'            player.Tell(seconds);\n','')]
for name,f,a,b in M:
    s=open(f).read()
    if s.count(a)<1: print('BAD',name,flush=True); continue
    open(f,'w').write(s.replace(a,b,1)); o=subprocess.run(['timeout','300','dotnet','test','Tests/Unity/Relay.Game.CloudTests','--nologo','--filter','FullyQualifiedName~SoundTests'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]; x=[l.split('Failed ')[1].split(' [')[0][:60] for l in o.splitlines() if l.startswith('  Failed ')]
    print('COMPILE' if e else 'caught' if x else 'NOT CAUGHT',name,x[:2],(e or [''])[0][-120:],flush=True); open(f,'w').write(s)

EOF
python3 /tmp/b2.py
