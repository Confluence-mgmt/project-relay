dotnet publish Server/Relay.Service -c Debug -r linux-x64 --self-contained true -o /tmp/self --nologo -v quiet && ls /tmp/self | wc -l
cat > /tmp/try.py <<'P'
import subprocess,json,urllib.request,time,uuid,os,re,signal
env={'PATH':'/nowhere','HOME':'/tmp'}
p=subprocess.Popen(['/tmp/self/Relay.Service','--identity','stand-in','--port','0'],env=env,stdout=subprocess.PIPE,text=True)
l=p.stdout.readline(); print(l.strip()); base=re.search(r'http://\S+?(?=[,\s])',l).group(0).rstrip('/')
S=None
def call(m,path,b=None):
    r=urllib.request.Request(base+path,None if b is None else json.dumps(b).encode(),{'Content-Type':'application/json',**({'Authorization':'Bearer '+S} if S else {})},method=m)
    try: return json.load(urllib.request.urlopen(r))
    except urllib.error.HTTPError as e: return e.code,e.read().decode()
import glob
rules=os.environ['RULES'];build=int(os.environ['BUILD']);proto=int(os.environ['PROTO'])
a=call('POST','/v1/sessions',dict(proof='Mia',protocol=proto,build=build,rules=rules)); S=a['session']
call('POST','/v1/rooms',{'id':str(uuid.uuid4())})
def act(x,**k): return call('POST','/v1/room/action',dict(id=str(uuid.uuid4()),expects=call('GET','/v1/room')['room']['revision'],action=x,**k))
for x,k in (('FillWithBots',{}),('StartCheck',{}),('LockHero',{'hero':'kite'})): r=act(x,**k); print(x,r['outcome'],r['room']['phase'])
m=r['room']['matchId']
for i in range(60):
    c=call('POST',f'/v1/matches/{m}/connect')
    if c['outcome']=='Done': break
    time.sleep(.5)
print('connect',c['outcome'],'after',i/2,'s')
for d in glob.glob('/proc/[0-9]*/cmdline'):
    try: w=open(d).read().split('\0')
    except OSError: continue
    if len(w)>1 and w[-2]=='match': print('match server:',w[:-1],'exe',os.readlink(d[:-7]+'exe'))
p.send_signal(signal.SIGTERM); time.sleep(1); p.send_signal(signal.SIGTERM); print(p.communicate(timeout=20)[0][-600:]); print('exit',p.returncode)
P
mkdir /tmp/v; cat > /tmp/v/v.csproj <<X
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><Reference Include="/tmp/self/Relay.*.dll" /></ItemGroup></Project>
X
echo 'System.Console.WriteLine($"PROTO={Relay.Protocol.MessageCodec.ProtocolVersion} BUILD={Relay.Protocol.GameVersion.Build} RULES={Relay.Protocol.GameVersion.RulesHash:x16}");' > /tmp/v/v.cs
export $(dotnet run --project /tmp/v 2>/dev/null | tail -1); echo "$PROTO $BUILD"; python3 /tmp/try.py
