#!/usr/bin/env bash
# Pushes the current branch and waits for GitHub's full check of exactly this commit. About two minutes, and it costs our
# own machine nothing. Agents use this instead of scripts/check.sh. On a failure it shows the end of GitHub's log.
#   scripts/ci.sh                 commit first; exit 0 only if the check passed
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
R=repos/Confluence-mgmt/project-relay; branch=$(git branch --show-current); sha=$(git rev-parse HEAD)
case "$branch" in claude/*) ;; *) echo "ci: only for claude/ branches, this is '$branch'"; exit 2 ;; esac
[ -z "$(git status --porcelain --untracked-files=no)" ] || { echo "ci: commit your changes first"; exit 2; }
python3 -I scripts/lint_project.py | tail -1
git push -q origin "HEAD:refs/heads/$branch" 2> >(grep -v negotiation >&2)
echo "ci: waiting for ${sha:0:8} on $branch"
for _ in $(seq 1 110); do
  sleep 8
  line=$(gh api "$R/commits/$sha/check-runs" --jq '[.check_runs[]|select(.name=="check" or .name=="animation")]|group_by(.name)|map(sort_by(.started_at)|last)|(map(select(.conclusion=="failure"))+map(select(.status!="completed"))+.)[0]|"\(.id) \(.status) \(.conclusion)"' 2>/dev/null || true)
  case "$line" in *" completed "*) break ;; esac
done
case "$line" in
  *" completed success") echo "check: PASSED (GitHub, ${sha:0:8})" ;;
  *" completed "*) gh api "$R/actions/jobs/${line%% *}/logs" 2>/dev/null | sed -E 's/^[0-9TZ:.-]+ //' | grep -E "\[FAIL\]|FAILED|Error|Error Message|Assert|Expected|Actual|error |check:" -A3 | tail -60
                   echo "check: FAILED (GitHub, ${sha:0:8})"; exit 1 ;;
  *) echo "ci: no answer after 15 minutes (${line:-no run})"; exit 3 ;;
esac
