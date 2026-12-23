python3 - <<'P'
f='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; s=open(f).read()
a='            if (_kept?.Order.Sequence == refused.Sequence) _kept = null;\n'; assert s.count(a)==1
s=s.replace(a,a+'            foreach (var order in _orders) if (order.Sequence == refused.Sequence) order.IsRefused = true;\n')
a='            if (!(AbilitySlots.Of(order.Verb) is AbilitySlot slot))\n'; assert s.count(a)==1
s=s.replace(a,'            if (order.IsRefused) return;\n'+a); open(f,'w').write(s)
f='Game/Packages/com.relay.client/Runtime/Client/OwnOrder.cs'; s=open(f).read()
s=s.replace('        public bool IsDone','        public bool IsRefused { get; set; }\n        public bool IsDone',1); open(f,'w').write(s)
P
rm -f /tmp/zz.txt; dotnet test Tests/Relay.Client.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~ZzMira.Predicted" 2>&1 | grep -aE "error|Passed!|Failed!" | sort -u; echo "== with the fix of T-145"; cat /tmp/zz.txt
