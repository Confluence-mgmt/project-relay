# Only the last part of the check, as it is, and with a debug build in place of the release of relay-steam, and with only one of the two in it.
{ echo 'set -euo pipefail; log=$(mktemp)'; sed -n '/^echo "== 4\/4/,$p' scripts/check.sh; } > /tmp/part.sh
echo "as it is"; time bash /tmp/part.sh; echo "exit $?"
sed 's/publish Server\/Relay.Steam -c Release/publish Server\/Relay.Steam -c Debug/' /tmp/part.sh > /tmp/p2.sh; echo "debug"; bash /tmp/p2.sh; echo "exit $?"
sed '/steam\/Relay.DevNet.dll/d' /tmp/p2.sh > /tmp/p3.sh; echo "debug, first question left out"; bash /tmp/p3.sh; echo "exit $?"
echo "with train-7"; git fetch -q origin claude/train-7 2>&1; git log -1 --format=%h FETCH_HEAD && git checkout -q -f FETCH_HEAD -- Server Core Game/Packages Tests Relay.slnx 2>&1; bash /tmp/part.sh; echo "exit $?"
