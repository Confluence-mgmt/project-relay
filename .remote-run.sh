{ echo 'set -euo pipefail; log=$(mktemp)'; sed -n '/^echo "== 4\/4/,$p' scripts/check.sh; } > /tmp/part.sh
git fetch -q origin claude/train-7 2>&1; git log -1 --format=%h FETCH_HEAD; rm -rf Server Core Game/Packages Tests; git checkout -q -f FETCH_HEAD -- Server Core Game/Packages Tests Relay.slnx; bash /tmp/part.sh 2>&1 | tail -5; echo "exit ${PIPESTATUS[0]}"
sed 's/publish Server\/Relay.Steam -c Release/publish Server\/Relay.Steam -c Debug/' /tmp/part.sh > /tmp/p2.sh; echo "debug"; bash /tmp/p2.sh 2>&1 | tail -3
