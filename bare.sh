# Does what a person would do: run setup, run every command it prints, run setup again, then the check.
set -uo pipefail
git config --global --add safe.directory '*'   # the folder came from outside this container
n=0
while :; do
  n=$((n+1)); echo "#### setup, time $n"; bash scripts/setup.sh > /tmp/said 2>&1; code=$?; tail -25 /tmp/said; echo "RESULT setup $n exit $code"
  [ $code = 0 ] && break; [ $n -ge 3 ] && exit 1
  sed -n 's/^      //p' /tmp/said | while IFS= read -r line; do echo "#### run: $line"; bash -c "$line" < /dev/null > /tmp/did 2>&1; echo "RESULT command exit $?"; tail -3 /tmp/did; done
  # A new terminal: on Windows the programs come into the path of the next one.
  if [ -n "${NEW_PATH:-}" ]; then eval "$NEW_PATH"; fi
done
bash scripts/check.sh > /tmp/checked 2>&1; code=$?; grep -E "Passed!|Failed!|^ *Failed |check:|== " /tmp/checked; [ $code = 0 ] || tail -40 /tmp/checked; echo "RESULT check exit $code"; exit $code
