#!/usr/bin/env bash
# Runs a script on GitHub's machine (4 cores, many at once, free while the repo is public) and shows what it printed.
# For everything that takes more than about a minute: batches of deliberate breaks, simulations, long test runs.
#   scripts/remote.sh /tmp/batch.sh          from inside your worktree, with uncommitted changes and all
# The script starts in the root of the repo, a fresh copy of your working files. dotnet and python3 are there. Print what you
# need: only the log comes back (the last 400 lines, all of it in the file it names). Never put secrets or bought files in it:
# the repo and its logs are public.
set -euo pipefail
script=$(realpath "${1:?which script?}"); cd "$(git rev-parse --show-toplevel)"
R=repos/Confluence-mgmt/project-relay; log="/tmp/run-$(date +%H%M%S)-$RANDOM.log"
# Branches cannot be deleted from here, so each worktree keeps one for its runs, and a second and third for runs side by side.
base="claude/run-$(basename "$PWD")"; name=
for i in 1 2 3; do
  exec {lane}>"/tmp/${base//\//-}-$i.lock"
  if flock -n "$lane"; then name="$base-$i"; break; fi
done
[ -n "$name" ] || { echo "remote: this worktree already has three runs going"; exit 75; }
index=$(mktemp -u); trap 'rm -f "$index"' EXIT
export GIT_INDEX_FILE=$index
git read-tree HEAD; git add -A
blob=$(git hash-object -w "$script"); git update-index --add --cacheinfo "100755,$blob,.remote-run.sh"
for f in .github/workflows/remote.yml .github/workflows/check.yml; do   # an older branch may not have them yet
  b=$(git rev-parse -q --verify "origin/main:$f") && git update-index --add --cacheinfo "100644,$b,$f"
done
tree=$(git write-tree); unset GIT_INDEX_FILE
old=$(git ls-remote origin "refs/heads/$name" | cut -f1); [ -z "$old" ] || git fetch -q origin "$old"
sha=$(git commit-tree "$tree" -p HEAD ${old:+-p "$old"} -m "Throwaway run of $(basename "$script")")
git push -q origin "$sha:refs/heads/$name" 2> >(grep -v negotiation >&2)
echo "remote: $name is running"
line=
for _ in $(seq 1 360); do
  sleep 8
  line=$(gh api "$R/commits/$sha/check-runs" --jq '[.check_runs[]|select(.name=="remote")][0]|"\(.id) \(.status) \(.conclusion)"' 2>/dev/null || true)
  case "$line" in *" completed "*) break ;; esac
done
gh api "$R/actions/jobs/${line%% *}/logs" 2>/dev/null | sed -E 's/^\xEF\xBB\xBF//; s/^[0-9TZ:.-]+ //' | sed -n '/^REMOTE-BEGIN/,/^REMOTE-END/p' > "$log" || true
tail -400 "$log"; echo "remote: whole log in $log"
case "$line" in *" completed success") exit 0 ;; *" completed "*) exit 1 ;; *) echo "remote: no answer (${line:-no run})"; exit 3 ;; esac
