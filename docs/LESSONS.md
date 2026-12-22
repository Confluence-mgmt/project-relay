# Lessons

When the same mistake has happened twice, add a row and add the check. The check goes in
`scripts/check.sh` or the tests. This file is only the list.

| Mistake | Happened on | The check that now stops it |
|---|---|---|
| A timing test failed only because the machine was overloaded | T-023 review, then a docs change on main, 22 Dec | `scripts/check.sh` lets one full check run at a time per machine. T-031 makes the test count work instead of time |
| The new "one check at a time" lock was held for ever by a .NET helper process, and the next check waited nine minutes | 22 Dec | `scripts/check.sh` uses `flock -o`, so nothing it starts can inherit the lock |
| The hourly backstop took the loop into a second chat, and Michael had two chats for one project | 22 Dec | The hourly task is off. The only backstop is a reminder into this same chat |
