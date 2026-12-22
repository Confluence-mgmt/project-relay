## T-016 Prove Phase 1

**User:** Michael checks the finish line himself.

**Lane:** serial

**Machine:** pc

**Spec:** 24 (evidence fields), 27 (week 2 row), X01 except the control service

**Owns:** `docs/evidence/phase-1.md`

**Stays out of:** All code. A problem found here becomes its own ticket

**Blocked by:** T-013, T-015

**Done when:**
1. From a brand new clone: setup, `scripts/check.sh`, server package and Windows package all succeed, with times written down.
2. Michael plays the two-window duel and confirms the HP matches.
3. That match's replay verifies on the PC and in the cloud with the same checksums.
4. `docs/evidence/phase-1.md` lists build, rules version, seed, machine, conditions, expected, seen, and where the files are.
5. Hours, waiting time and usage for the two weeks are recorded, as section 27 asks.

**Must-hold:** 1, 2
