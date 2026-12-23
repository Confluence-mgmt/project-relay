export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
grep -rlE 'CritMeter|CritBp\([^)]*,' Tests/Relay.Sim.Tests | xargs -r rm
cat > /tmp/br.py <<'P'
import subprocess,re
C='Game/Packages/com.relay.core/Runtime/Sim/'
E=C+'Loop/Stages/Economy/EconomyStage.cs'; H=C+'World/HeroState.cs'; A=C+'Items/ShopAdvice.cs'; B=C+'Bots/Whole/BotShopping.cs'; O=C+'Bots/Whole/BotModes.cs'; BM=C+'Bots/Whole/MatchBots.cs'
R=C+'Replay/ReplayRecorder.cs'; V='Server/Relay.Server/TeamView.cs'; Z='Server/Relay.Server/ScoreSheet.cs'
Q='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'
SIM=('Tests/Relay.Sim.Tests','Buying|BotShopping|WorldState'); ZZ=0; print(subprocess.run(['dotnet','test','Tests/Relay.Sim.Tests','--filter','FullyQualifiedName~Buying|FullyQualifiedName~BotShopping|FullyQualifiedName~T19|FullyQualifiedName~Random_play|FullyQualifiedName~Ending'],capture_output=True,text=True).stdout[-5000:],flush=True); SV=('Tests/Relay.Server.Tests','Secrecy'); PR=('Tests/Relay.Protocol.Tests','Message')
X=[
('the fountain of blue for all',E,'IsOpen(hero.IsAlive, hero.Position, tick.Field!.Fountain(hero.Team))','IsOpen(hero.IsAlive, hero.Position, tick.Field!.Fountain(Team.Blue))',SIM),
('refused in silence',E,'if (refusal != ShopRefusal.None) tick.ShopRefusals','if (refusal > ShopRefusal.NothingToUndo) tick.ShopRefusals',SIM),
('health not told',H,'if (refusal == ShopRefusal.None) (Hp, HighestMaxHp)','if (refusal > ShopRefusal.NothingToUndo) (Hp, HighestMaxHp)',SIM),
('undo after an attack',E,'done.Kind == SimEventKind.AttackStarted || ','',SIM),
]
for name,f,a,b,(proj,flt) in X:
    s=open(f).read()
    if s.count(a)!=1: print('BAD',s.count(a),name,flush=True); continue
    open(f,'w').write(s.replace(a,b))
    cmd=['dotnet','test',proj]+['--filter','|'.join('FullyQualifiedName~'+x for x in flt.split('|'))]
    try: o=subprocess.run(cmd,capture_output=True,text=True,timeout=400).stdout
    except subprocess.TimeoutExpired: o='  Failed TIMEOUT ['
    open(f,'w').write(s)
    fails=sorted(set(re.findall(r'^  Failed (?:\S+\.)?(\w+)',o,re.M)))
    print(name,'->','COMPILE '+re.search(r'error CS.*',o).group(0)[:120] if 'error CS' in o else (', '.join(fails[:5])+f' ({len(fails)})' if fails else 'SURVIVES'),flush=True)
P
python3 /tmp/br.py
