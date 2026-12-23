T=Tests/Relay.Service.Tests/ServiceTests.cs; G=Server/Relay.Service/SeatGate.cs; cp $T /tmp/new.cs; cp $G /tmp/g.cs
run(){ timeout 200 dotnet test Tests/Relay.Service.Tests --nologo --filter "FullyQualifiedName~ServiceTests.Tokens" 2>&1 | grep -E "error |Too long|still watches|cs:line|ed!" | cut -c1-260 | sort -u; }
slow(){ python3 - <<'P'
f="Tests/Relay.Service.Tests/ServiceTests.cs";s=open(f).read();a="            var first = mia.Match;\n";assert s.count(a)==1
open(f,"w").write(s.replace(a,a+"            await Task.Delay(500);\n"))
P
}
cp /tmp/new.cs $T; slow; echo "== new test, slower"; run
cp /tmp/new.cs $T
sed -i 's/            before?.CutOff();//' $G; echo "== old one not cut off"; run; cp /tmp/g.cs $G
dotnet build Tests/Relay.Service.Tests --nologo -v q | grep error
pids=; for i in $(seq $(( $(nproc) * 2 ))); do ( while :; do :; done ) & pids="$pids $!"; done
ok=0; for i in $(seq 25); do timeout 200 dotnet test Tests/Relay.Service.Tests --no-build --nologo --filter "FullyQualifiedName~ServiceTests.Tokens" > /tmp/o 2>&1 && ok=$((ok+1)) || grep -E "Too long|still|cs:line" /tmp/o | head -4 | cut -c1-250; done
kill $pids; echo "under load: $ok of 25"
