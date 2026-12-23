#!/usr/bin/env bash
# Merges one approved pull request, only when GitHub's check is green on its latest commit.
#   scripts/merge-pr.sh <number>
# The orchestrator runs it after a reviewer approves. It brings the branch up to date with main first.
set -euo pipefail
n=${1:?pull request number}; R=repos/Confluence-mgmt/project-relay
gh api -X PUT "$R/pulls/$n/update-branch" >/dev/null 2>&1 || true
sleep 6
sha=$(gh api "$R/pulls/$n" --jq .head.sha); s=none
for _ in $(seq 1 68); do
  s=$(gh api "$R/commits/$sha/check-runs" --jq '[.check_runs[]|select(.name=="check" or .name=="animation")]|group_by(.name)|map(sort_by(.started_at)|last)|(map(select(.conclusion!="success" and .status=="completed"))+map(select(.status!="completed"))+.)[0]|"\(.status) \(.conclusion)"')
  case "$s" in "completed "*) break ;; esac
  sleep 8
done
echo "#$n ${sha:0:7} check: $s"
[ "$s" = "completed success" ] || exit 1
gh api -X PUT "$R/pulls/$n/merge" -f merge_method=squash -f "sha=$sha" --jq '"#'"$n"' merged: \(.merged)"'
