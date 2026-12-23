export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~One_seat|FullyQualifiedName~planted" 2>&1 | grep -E "error|^  Failed|Assert|Expected|Actual|Failed!|Passed!" | cut -c1-250
u=https://github.com/Confluence-mgmt/project-relay.git
r(){ (cd $1; dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -m2 "error"; for i in 1 2; do dotnet run --no-build -c Release --project Tools/Relay.Tools -- matrix rehearse > /tmp/$2.$i; tail -1 /tmp/$2.$i; done); }
git worktree add -f --detach /tmp/o HEAD >/dev/null 2>&1
(cd /tmp/o; git fetch -q --depth 1 origin main; git checkout -qf FETCH_HEAD); echo main; r /tmp/o a; echo now; r $PWD b
grep -v "on one core" /tmp/a.1 > /tmp/a; grep -v "on one core" /tmp/b.1 > /tmp/b; wc -l < /tmp/a; cmp /tmp/a /tmp/b && echo SAME VERDICT LINES
(cd /tmp/o; git fetch -q --depth 1 origin df4fa1676177ae8fdea5e1432281d36354d0a186; git checkout -qf FETCH_HEAD); echo wall; r /tmp/o c
cp Tools/Relay.Tools/Matrix/{Pairs,MatrixCommand}.cs /tmp/o/Tools/Relay.Tools/Matrix/; echo wall now; r /tmp/o d
grep -v "on one core" /tmp/c.1 > /tmp/c; grep -v "on one core" /tmp/d.1 > /tmp/d; wc -l < /tmp/c; cmp /tmp/c /tmp/d && echo SAME VERDICT LINES
