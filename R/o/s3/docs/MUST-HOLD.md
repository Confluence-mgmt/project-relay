# What must always hold

Each one is a thing that, if broken, makes the project wrong, not just unfinished.
A change that touches a line names it.

1. `scripts/check.sh` passes on main at all times. (GitHub runs it on every pull request and on main.)
2. The same seed and inputs always give the same checksums. (Sim replay tests, from T-010.)
3. The server alone decides hits, HP, cooldowns and results. A client only sends intent. (From T-008: no client message carries an outcome.)
4. No secret, licence file or restricted asset is ever in this public repo. (`scripts/lint_project.py` catches known key patterns. Assets need an intake record.)
5. The local-only, unauthenticated network is never in a release build. (Step 4 of `scripts/check.sh`.)
