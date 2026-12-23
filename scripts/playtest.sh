#!/usr/bin/env bash
# Our own playtest: average people play matches and duels, and one page says what feels wrong (docs/design/PLAYTEST.md).
#   scripts/playtest.sh            40 matches of each kind on GitHub's machine, about ten minutes, written into the page
#   scripts/playtest.sh 200        more of them
#   scripts/playtest.sh --here 2   on this machine, printed only
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
export PATH="$HOME/.dotnet:/opt/dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
play() { dotnet build Tools/Relay.Tools -c Release --nologo -v quiet >&2 && dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest "$1"; }
if [ "${1:-}" = --here ]; then play "${2:-2}"; exit; fi
count=${1:-40}; [[ "$count" =~ ^[0-9]+$ ]] || { sed -n '2,5p' "$0"; exit 2; }
work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
echo "bash scripts/playtest.sh --here $count" > "$work/playtest-run.sh"
scripts/remote.sh "$work/playtest-run.sh" | tee "$work/said" | tail -1
log=$(sed -n 's/^remote: whole log in //p' "$work/said")
python3 -I - "$log" docs/design/PLAYTEST.md <<'PY'
import re, sys
log, path = open(sys.argv[1], encoding="utf-8").read(), sys.argv[2]
found = re.search(r"^(\*\*relay-.*?)^SHEET$", log, re.S | re.M)
if not found: sys.exit("playtest: the log has no page")
page = open(path, encoding="utf-8").read()
start, end = "<!-- playtest: from here on scripts/playtest.sh writes -->\n", "<!-- playtest: to here -->"
head, rest = page.split(start); tail = rest.split(end)[1]
open(path, "w", encoding="utf-8").write(head + start + "\n" + found.group(1).strip() + "\n\n" + end + tail)
print(found.group(1).split("\nTo see")[0])
PY
echo "playtest: written to docs/design/PLAYTEST.md. The numbers behind it: $log"
