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
