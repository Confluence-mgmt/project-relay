## T-087 Verdicts by cause, before hero four

**User:** With six heroes we still read every strange case, because they come sorted by reason and not one by one.

**Lane:** parallel

**Machine:** cloud

**Spec:** `docs/VISION.md` point 3, `docs/design/MATRIX.md`

**Owns:** `Tools/Relay.Tools/Matrix/**`, `Tests/Relay.Tools.Tests/Matrix/**`, `docs/design/MATRIX.md`

**Stays out of:** Sim, server, client

**Blocked by:** T-082

**Good to know:** two heroes gave 15 flags, three gave 44, six would give about 480. The grouping is written down as a proposal in MATRIX.md. Six heroes also take about a minute in the check.

**Done when:**
1. One verdict covers one cause for one button, and a case that does not fit its cause shows up alone. → `MatrixTests.A_verdict_covers_its_cause_only`
2. A made-up set of six heroes stays under 60 verdicts and under 90 s on GitHub's machine. → `MatrixTests.Ready_for_six`
3. A new hero is one line, and the page says first what is new about him. → `docs/design/MATRIX.md`

**Must-hold:** none
