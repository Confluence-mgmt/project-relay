## T-151 Reading a snapshot makes no garbage

**User:** The game never hitches for a moment in the middle of a fight.

**Lane:** serial

**Machine:** cloud

**Spec:** 20, 21, 33, 34, T-144

**Owns:** `Tests/Relay.Client.Tests/QuietReadTests.cs`, and the reading side of `Relay.Protocol` and `ClientState`

**Stays out of:** what is on the wire, rules, guessing ahead

**Blocked by:** T-144

**Good to know:** reading a snapshot makes about 146 KB a second, the largest part since T-144.

**Done when:**
1. A normal snapshot makes 0 bytes after the first seconds of a fight of six. → `QuietReadTests`
2. Nobody keeps an object that is written over. → `QuietReadTests`
3. Not one byte on the wire changes. → existing tests

**Must-hold:** none
