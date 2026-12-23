## T-107 A bare machine can build it

**User:** Whoever clones the repo gets it running without guessing.

**Lane:** parallel

**Machine:** cloud

**Spec:** 20

**Owns:** `scripts/setup.sh`, `README.md`

**Stays out of:** Everything else

**Blocked by:** T-016

**Good to know:** found by T-016: on a bare Linux setup.sh does not mention libicu, python3 or Node 20, and on Windows without .NET it fails.

**Done when:**
1. On an empty Linux container and an empty Windows machine setup says what is missing and how to get it, then the check passes. `scripts/check.sh` is green on both. → a run on GitHub, linked in the pull request

**Must-hold:** none
