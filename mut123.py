import subprocess
T='Server/Relay.Server/TeamView.cs';E='Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Economy/EconomyStage.cs';M='Game/Assets/Relay/Runtime/Shop/MatchShop.cs'
sv=('Tests/Relay.Server.Tests','ServerSecrecy');si=('Tests/Relay.Sim.Tests','BuyingTests');ui=('Tests/Unity/Relay.Game.CloudTests','MatchShopTests')
for n,f,a,b,(p,flt) in [
('unchanged server',T,'MaxHpOf(h)','MaxHpOf(h)',sv),('unchanged sim',T,'MaxHpOf(h)','MaxHpOf(h)',si),
('true max of the dead',T,'isImmune, MaxHpOf(h)','isImmune',sv),
('fallback is the true one',T,'(hero.Def.Stats is HeroStats stats ?','(hero.Def.Stats is HeroStats stats && hero.MaxHp > 0 ? hero.MaxHp : hero.Def.Stats is HeroStats stats2 ?',sv),
('own side is told the old one',T,'hero.Team == Team || hero.IsAlive ?','hero.IsAlive ?',sv),
('remembers the dead too',T,'if (hero.IsAlive && _seen','if (_seen',sv),
('alive also the old one',T,'hero.Team == Team || hero.IsAlive ?','hero.Team == Team ?',sv),
('no blow',E,'hero.Windup.HasValue || hero.Cast.HasValue','hero.Cast.HasValue',si),
('no cast',E,'hero.Windup.HasValue || hero.Cast.HasValue','hero.Windup.HasValue',si),
('return',E,'                hero.Bag.EndUndo(); // before the shop is open again, now for the living\n','',si),
('window as before',M,'Math.Min(lastHp, own.MaxHp)','lastHp',ui),
('never hurt',M,'own.Hp < Math.Min(lastHp, own.MaxHp)','own.Hp < 0',ui)]:
    s=open(f).read(); assert s.count(a)==1,(n,s.count(a))
    b=b.replace('new StatSheet(stats,','new StatSheet(stats2,'); x=s.replace(a,b)
    if 'stats2' in b: x=x.replace('? new StatSheet(stats,','? new StatSheet(stats2,')
    open(f,'w').write(x)
    r=subprocess.run(['dotnet','test',p,'-p:Optimize=true','--nologo','-v','n','--filter','FullyQualifiedName~'+flt],capture_output=True,text=True);o=r.stdout+r.stderr
    print(n,'->','BUILD '+[l for l in o.splitlines() if 'error' in l][0][:250] if 'error CS' in o else 'green' if r.returncode==0 else 'RED',sorted({l.strip().split(' [')[0][-90:] for l in o.splitlines() if '[FAIL]' in l or l.strip().startswith('Failed ') and 'load' not in l}),flush=True)
    open(f,'w').write(s)
