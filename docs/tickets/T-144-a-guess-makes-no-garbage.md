## T-144 A guessed tick makes no garbage

**User:** The game never hitches for a moment in the middle of a fight.

**Lane:** serial

**Machine:** cloud

**Spec:** 20, 21, 33, 34, T-072, T-111, T-116

**Owns:** `Tests/Relay.Client.Tests/QuietGuessTests.cs`, and the smallest needed lines that make new memory while guessing ahead, in the client and in the rules (never in a hero's own folder without telling its builder)

**Stays out of:** any change of a rule or a result: the checksum of every recorded match stays the same

**Blocked by:** T-116

**Good to know:** each guessed tick of the own hero makes about 2 KB, about 60 KB a second (T-121's builder). It comes from the rules, not from the screen. Unity's garbage collector turns such crumbs into small hitches. The server runs the same rules, so it gains too. Measure first, then take the largest pieces.

**Done when:**
1. In a normal 3v3 fight, a guessed tick makes 0 bytes after the first seconds, and the test fails when one lambda or list comes back. → `QuietGuessTests`
2. The server's tick: measured before and after, as little as is sensible. → `docs/design/PING.md`
3. All checksums as before, and no tick slower. → existing replay tests

**Must-hold:** 3
