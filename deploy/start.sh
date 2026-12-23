#!/bin/bash
# The first process in the box. It starts the service, and when the box is told to end it lets the matches that are being played come to their end.
# A second signal, or RELAY_LAST_MINUTES, ends them at once: then they are void.
# The service itself cannot refuse new matches yet. One that begins after the signal is not waited for.
set -u
last_minutes=${RELAY_LAST_MINUTES:-20}
result_seconds=20 # after the last match, for the players to fetch how it ended

say() { echo "box: $*"; }

# The process ids of all matches, one a line. Each is a child of the service whose last word is "match".
matches() {
  local file words
  for file in /proc/[0-9]*/cmdline; do
    mapfile -d '' -t words 2>/dev/null < "$file" || continue
    [ "${#words[@]}" -gt 1 ] && [ "${words[-1]}" = match ] && { file=${file#/proc/}; echo "${file%/cmdline}"; }
  done
}

signals=0
trap 'signals=$((signals + 1))' TERM INT

dotnet /app/Relay.Service.dll "$@" &
service=$!
code=0
while [ $signals = 0 ]; do
  wait "$service"; code=$?
  kill -0 "$service" 2>/dev/null || { say "the service ended by itself with code $code"; exit "$code"; }
done

mapfile -t playing < <(matches)
say "told to end. Matches that are played: ${#playing[@]}. They have $last_minutes minutes"
until=$((SECONDS + 60 * last_minutes))
had=${#playing[@]}
while [ ${#playing[@]} -gt 0 ] && [ $signals = 1 ] && [ $SECONDS -lt $until ] && kill -0 "$service" 2>/dev/null; do
  sleep 1 & wait $!
  left=()
  for id in "${playing[@]}"; do [ -d "/proc/$id" ] && left+=("$id"); done
  [ ${#left[@]} = ${#playing[@]} ] || say "matches that are still played: ${#left[@]}"
  playing=("${left[@]}")
done
if [ ${#playing[@]} = 0 ] && [ "$had" -gt 0 ]; then
  for ((i = 0; i < result_seconds && signals == 1; i++)); do sleep 1 & wait $!; done
fi
[ ${#playing[@]} = 0 ] || say "${#playing[@]} matches do not come to their end"
kill -TERM "$service" 2>/dev/null
while kill -0 "$service" 2>/dev/null; do wait "$service"; code=$?; done
say "the service ended with code $code"
exit "$code"
