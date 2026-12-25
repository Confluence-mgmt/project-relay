cat > /tmp/m.py <<'P'
import subprocess,re
P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'
S,O,M,G,K,B,W=P+'SnapshotMessage.cs',P+'OwnSnapshot.cs',P+'MatchChange.cs',P+'SnapshotPool.cs',P+'MatchSnapshot.cs',P+'SmithSnapshot.cs',C+'ClientState.cs'
A=[('none',S,'',''),
('own shared with the older one',S,'            Own = _keptOwn ??= new OwnSnapshot();\n            Own.Copy(own);','            Own = own;'),
('match shared',S,'            if (match != null) Match!.Copy(match);','            if (match != null) Match = match;'),
('smith shared',S,'            if (smith != null) Smith!.Copy(smith);','            if (smith != null) Smith = smith;'),
('ramparts not cleared',S,'            _ramparts.Clear();\n            (Own','            (Own'),
('smith left over',S,'(null, null, null, null);','(null, null, null, Smith);'),
('gone not cleared',S,'            _gone.Clear();\n            _ramparts.Clear();\n            (Own','            _ramparts.Clear();\n            (Own'),
('statuses left over',O,'            _statuses.Clear();\n',''),
('cast left over',O,'            Cast = null;\n',''),
('buff left over',O,'            DamageBuff = null;\n',''),
('claims left over',B,'            _claims.Clear();\n',''),
('phase left over',M,'            _phase = null;\n',''),
('units left over',M,'            _units.Clear();\n',''),
('returns left over',M,'            _returns.Clear();\n',''),
('given back while it is shown',W,'if (!_recent.Contains(snapshot) && !_baselines.Contains(snapshot)) _pool','if (!_baselines.Contains(snapshot)) _pool'),
('given back while one builds on it',W,'if (!_recent.Contains(snapshot) && !_baselines.Contains(snapshot)) _pool','if (!_recent.Contains(snapshot)) _pool'),
('deltas never come back',W,'            Drop(snapshot); // a delta','            // a delta'),
('xx',S,'            _pool = null;\n            return true;','            return true;'),
('a new ack',G,'_ack.With(tick)','new SnapshotAckMessage(tick)'),
('a new one each time',G,'if (snapshot.LeaveTo(this)) _free.Enqueue(snapshot);',''),
('a lambda in the client',W,'            bool isNew = TryApply(snapshot);','            bool isNew = _baselines.Exists(b => b == snapshot) || TryApply(snapshot);'),
('own hero keeps the last one',C+'OwnHero.cs','            _newest = _newest.Copy();','            if (_newest == null) return;'),
('units grow later',K,'ManyUnits = 64','ManyUnits = 0')]
for name,f,a,b in A:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a),flush=True); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Relay.Client.Tests --nologo --filter "FullyQualifiedName~SnapshotGarbage|FullyQualifiedName~MatchClientTests|FullyQualifiedName~ClientStateTests"',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    print(name,'->',sorted(set(re.findall(r'^\s+Failed [\w.]*\.(\w+)',r,re.M))) or re.findall(r'error \w+\d+[^\n]{0,110}',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    open(f,'w').write(src)
P
python3 -I /tmp/m.py
