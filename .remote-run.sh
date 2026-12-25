export ZZOUT=/tmp/zz.txt; W=$PWD
run(){ rm -f $ZZOUT; dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~$1" 2>&1 | grep -E 'error|Failed|Message|Exception' | head -5; cat $ZZOUT; }
git fetch -q --depth 1 origin 33438bccce2b9c5a81d59cdcd8ac60225ef56c16; git worktree add -q /tmp/m FETCH_HEAD; cp Tests/Relay.Client.Tests/Zz*.cs /tmp/m/Tests/Relay.Client.Tests/
echo "HEAD"; run ZzEq > /tmp/h.txt; tail -1 /tmp/h.txt
cd /tmp/m; echo "MAIN $(git rev-parse --short HEAD)"; run ZzEq > /tmp/mm.txt; tail -1 /tmp/mm.txt; echo "DIFFERENT LINES:"; diff <(grep ^seed /tmp/h.txt) <(grep ^seed /tmp/mm.txt) && echo none; grep ^seed /tmp/h.txt | cut -c1-170 | head -20
for i in 1 2; do cd $W; echo "HEAD speed"; run ZzSpeed; cd /tmp/m; echo "MAIN speed"; run ZzSpeed; done
cd $W; F=Game/Packages/com.relay.core/Runtime/Sim/Movement/MovementStage.cs
for v in 1234567 -5; do sed -i "s/Array.Clear(before, 0, before.Length);/for (int z = 0; z < before.Length; z++) before[z] = $v;/" $F; grep -c "before\[z\] = $v" $F; echo "GARBAGE in before: $v"; run ZzEq > /tmp/g.txt; diff <(grep ^seed /tmp/h.txt) <(grep ^seed /tmp/g.txt) > /dev/null && echo same; sed -i "s/for (int z = 0; z < before.Length; z++) before\[z\] = $v;/Array.Clear(before, 0, before.Length);/" $F; done
