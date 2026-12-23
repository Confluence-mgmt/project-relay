# Turning the dials up

This kit is relaxed on purpose. If a project starts to hold money, real user data, or
anything you would be upset to see broken in public, turn these up before going further.

| Dial | Relaxed (this kit) | Strict |
|---|---|---|
| Repo | Anything | Private, main protected |
| Merge | Agent merges on a pass | Required checks on the host. A person approves what touches money or user data |
| Review | One reviewer | Reviewer plus a second, attacker-style reviewer on risky code |
| Checks | One command | The same command as a required check on every pull request, plus static analysis |
| Must-hold list | Three to five lines | Every line with its own test, named in each change that touches it |
| Decisions | Only hard-to-undo ones | One record per decision, with options and evidence |
| Borrowed code | Use freely within its licence | Every changed line listed with its reason |
| Secrets | Never in files or messages | Same, plus a scan in the check |

`optional/github-check.yml` is the first step: it runs `scripts/check.sh` on every pull request.
