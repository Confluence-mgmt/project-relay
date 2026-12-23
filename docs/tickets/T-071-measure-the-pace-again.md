## T-071 Measure the pace again

**User:** The new pace is proven in hundreds of real bot matches, not only on paper.

**Lane:** serial

**Machine:** cloud

**Spec:** 24, `docs/design/PACE.md` (ticket F), `docs/VISION.md` point 1

**Owns:** `docs/design/PACE-MEASURED.md`

**Stays out of:** Code. A wrong number becomes a ruling and a ticket

**Blocked by:** T-066, T-068, T-070, T-076

**Good to know:** Early bots never broke a core, a crude siege mode did in 8 of 10, so measure only with bots that try to finish. The last claimer of the Smith wins 7 in 10 in simple bot matches: accept at most 65%, first try rams 1, 1, 2, 3. Bounties, gate gold and ranks do not change the length, death times, rams and gate HP do. 120 matches are too few: the same rules gave 16% and 30% at the clock. Measure also how often the last claimer of the Smith wins. turn one screw at a time: the bounty thresholds (2 to 8%) for leads, the 45 in the death time for length.

**Done when:**
1. `relay-tools match` over at least 600 matches with several heroes: half over between 12:30 and 14:00, at most 30% reach 15:00, first gate 8:00 to 11:00, a team one rank ahead at 8:00 wins 60 to 75%, at least 1 in 4 comes back, the last claimer of the Smith wins at most 65%. Anything outside is explained and turned.

**Must-hold:** none
