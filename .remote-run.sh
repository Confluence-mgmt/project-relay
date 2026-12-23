export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
git fetch -q --depth 1 origin claude/T-103-every-press 2>/dev/null || git fetch -q --depth 1 https://github.com/Confluence-mgmt/project-relay.git claude/T-103-every-press
git worktree add -f /tmp/old FETCH_HEAD >/dev/null 2>&1
go(){ (cd $1; dotnet build -c Release Tools/Relay.Tools 2>&1 | grep -E "error" ; for h in "braum,jinwoo,kite" "braum,braum,kite"; do echo "== $2 $h against jinwoo,jinwoo,kite"; dotnet run --no-build -c Release --project Tools/Relay.Tools -- match --count 120 --seed 7 --heroes $h --other-heroes jinwoo,jinwoo,kite 2>&1 | tail -40; done > /tmp/$2.txt); }
go /tmp/old OLD & go $PWD NEW & wait; cat /tmp/OLD.txt /tmp/NEW.txt
