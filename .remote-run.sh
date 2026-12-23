cat > /tmp/mm.py <<'X'
import subprocess,re
D='Game/Packages/com.relay.client/Runtime/Client/';K=D+'LeadClock.cs';M=D+'MatchClient.cs';O=D+'OwnHero.cs'
L=[(None,K,'',''),
('first order at once',M,'            _nextPacket = now - _nextPacket < ThirdsPerPacket ? _nextPacket + ThirdsPerPacket : now + ThirdsPerPacket;\n','            if (_packet != null) _nextPacket = now - _nextPacket < ThirdsPerPacket ? _nextPacket + ThirdsPerPacket : now + ThirdsPerPacket;\n'),
('aims at the edge',K,'ArrivalOf(quickest) - 0.5 + _frame / 2','ArrivalOf(quickest)'),
('aims at the other edge',K,'ArrivalOf(quickest) - 0.5 + _frame / 2','ArrivalOf(quickest) - 0.95'),
('no frame',K,'ArrivalOf(quickest) - 0.5 + _frame / 2','ArrivalOf(quickest) - 0.5'),
('join did not wait',K,'from = to - 1;','from = to;'),
('answers ignored',K,'if (_orders.Count > 0)','if (_orders.Count > 99)'),
('join for ever',K,'                _isRoundTripKnown = false;\n',''),
('old answers for ever',K,'_orders.Count > FewestOrders && Answered()','_orders.Count > 99 && Answered()'),
('one outlier decides',K,'int skipped = _orders.Count / AnswersForOneWrong;','int skipped = 0;'),
('few skipped',K,'AnswersForOneWrong = 9','AnswersForOneWrong = 3'),
('start tick unused',O,'StartOf(order, earlier.Tick, snapshot) + 1 ?? snapshot.Tick','snapshot.Tick'),
('sent at giving',O,'if (order.Sequence == 0) order.SentAt = ClockOf(_nowMs);','order.SentAt ??= ClockOf(_nowMs) - 0.5;'),
('behind snapshots',K,'Math.Max(quickest, ArrivalOf(quickest)','Math.Max(quickest - 5, ArrivalOf(quickest)'),
('lost join believed',K,'ticks <= BelievedRoundTrip','true || ticks <= BelievedRoundTrip'),
]
for n,f,a,b in L:
    o=open(f).read()
    if n:
        if o.count(a)!=1: print('MUT',n,'NOT APPLIED',o.count(a),flush=True); continue
        open(f,'w').write(o.replace(a,b))
    t=subprocess.run(['timeout','300','dotnet','test','Tests/Relay.Client.Tests','--filter','FullyQualifiedName~PredictionTests|FullyQualifiedName~MatchClientTests|FullyQualifiedName~NewCastRules'],capture_output=True,text=True).stdout
    e=re.findall(r'error \w+: .{0,80}',t)[:1]; r=sorted(set(re.findall(r'Failed Relay\S*\.(\w+)[ (]',t)))
    print('MUT',n,e or ('CAUGHT' if r else 'SURVIVED'),r[:4],flush=True); open(f,'w').write(o)
X
python3 /tmp/mm.py
