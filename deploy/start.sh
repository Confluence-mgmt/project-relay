#!/bin/bash
# The first process in the box. It passes on what the box is told and ends with the service. The service knows what an end means (docs/design/SERVICE.md):
# at the first signal it takes no new rooms and matches and lets the running ones finish, at the second it ends at once.
# After RELAY_LAST_MINUTES this sends the second one itself, so that nobody has to wait for ever.
set -u
last_minutes=${RELAY_LAST_MINUTES:-20}
if [[ ! $last_minutes =~ ^[1-9][0-9]{0,2}$ ]]; then
  echo "box: RELAY_LAST_MINUTES is \"$last_minutes\". It has to be a whole number of minutes from 1 to 999" >&2
  exit 2
fi
signals=0

pass_on() {
  signals=$((signals + 1))
  kill -TERM "$service" 2>/dev/null
  if [ $signals = 1 ]; then
    echo "box: told to end. What is played has $last_minutes minutes"
    (sleep $((60 * last_minutes)); echo "box: the $last_minutes minutes are over"; kill -TERM $$) &
  else
    echo "box: told again, so at once"
  fi
}

# A session of its own: Ctrl+C in a terminal goes to everybody in the same one, and the service would count it twice.
setsid dotnet /app/Relay.Service.dll "$@" &
service=$!
trap pass_on TERM INT

# A signal ends "wait" too. Only when the service is gone it is over.
code=0
while kill -0 "$service" 2>/dev/null; do wait "$service"; code=$?; done
if [ $signals = 0 ]; then echo "box: the service ended by itself with code $code"; else echo "box: the service ended with code $code"; fi
exit "$code"
