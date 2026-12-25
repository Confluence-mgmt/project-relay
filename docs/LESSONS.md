# Lessons

When the same mistake has happened twice, add a row and add the check. The check goes in
`scripts/check.sh` or the tests. This file is only the list.

| Mistake | Happened on | The check that now stops it |
|---|---|---|
| A timing test failed only because the machine was overloaded | T-023 review, then a docs change on main, 22 Dec | `scripts/check.sh` lets one full check run at a time per machine. T-031 makes the test count work instead of time |
| The new "one check at a time" lock was held for ever by a .NET helper process, and the next check waited nine minutes | 22 Dec | `scripts/check.sh` uses `flock -o`, so nothing it starts can inherit the lock |
| The hourly backstop took the loop into a second chat, and Michael had two chats for one project | 22 Dec | The hourly task is off. The only backstop is a reminder into this same chat |
- 22 Dec: a `cd` into a folder that no longer existed failed, and the next command moved the main checkout. Join them: `cd folder && git ...`, never two lines.
- 22 Dec: a ranked hero has more HP than his definition. The snapshot sent the definition's number, so a full match would have been voided at the first rank. Found by a reviewer who played the full map before it was needed.
- 23 Dec: 62 sounds were built from recordings marked CC0 by an archive uploader. The reels are old Hollywood studio effects and nobody released them. The reviewer read the collection's own pages; the builder had only read the mark. They were on a public branch by then. Now R104: rights first, commit after.
- 23 Dec: a merge command held an unreviewed pull request (#102) beside a reviewed one, and was blocked. A merge names only pull requests whose approval has been read, with the approved commit beside each.
- 23 Dec: all worktrees share one list of stashes, and two of them crossed. Nobody uses `git stash` here: commit to your own branch, or merge with the changes in place.
- 23 Dec: a notes commit went to main under a wrong title and without its new files, because a folder's path was wrong and the script went on. Scripts that commit stop at the first error (`cd ... || exit 1`).
- 23 Dec: eighteen agents on two cores: load 130, and a build of one minute took ten. A normal run in `scripts/turn.sh` now ends after 3 minutes. Whole test projects, breaks and series go to GitHub's machines (`scripts/remote.sh`), which run many at once.
- 23 Dec: squashed merges made work that stood on them conflict with itself, for hours. Merges keep the history (R131). GitHub sometimes still says "conflict" where git joins cleanly: join it here and push.
- 23 December: #99 (settings) was "merged" and marked done, but it was aimed at the branch of T-099, which had already gone to main. So nothing reached main, and I told an agent it was there. `scripts/merge-pr.sh` now refuses a pull request that is not aimed at main. After a merge, "done" means: its files are on main.
- 23 December: every commit was checked twice, once for the branch and once for the pull request. Our own pull requests now get one check. The machines wait less.
- 23 December: #113 (Braum's moves) and #114 (stats) were each green, and main was red after both: the clips' reader looked for numbers that #114 had moved to another file. Both checks ran before the other was in. `scripts/merge-pr.sh` now joins and checks again when main moved during the check. And: Python tools read rule numbers out of C# text, so whoever moves such numbers searches `Tools/` for readers.
- 23 December: several approved changes go to main together: one branch from main, `git merge` of each approved commit, one check, one merge. GitHub marks the single ones as merged. Four changes cost 10 minutes instead of 35, and what is checked is what main becomes.
- 23 to 25 December: about 25 agents used up the weekly limit, and everything stood still for 31 hours. Nothing was lost, but five builders had work that was not committed and three had commits only on this machine. Rule: commit and push after every step. After a restart: read PROGRESS.md, push what lies in the work folders, resume the agents by message (start new ones where that is refused), merge what is approved. Wake-ups are set days ahead, so the loop starts again by itself when the limit resets.
