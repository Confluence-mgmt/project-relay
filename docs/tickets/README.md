# Ticket index

One line per ticket. Workers do not read this file. They read their own ticket.
States: `todo`, `in flight`, `review`, `merged`, `parked`. Only the orchestrator changes them.

| Ticket | Name | Lane | Machine | Blocked by | State |
|---|---|---|---|---|---|
| T-001 | Whole-number geometry | parallel | cloud | none | merged |
| T-002 | Random streams and state checksums | parallel | cloud | none | merged |
| T-003 | Safe reading and writing of network bytes | parallel | cloud | none | merged |
| T-004 | World state, commands and events | serial | cloud | T-001, T-002 | merged |
| T-005 | Command intake | parallel | cloud | T-004 | merged |
| T-006 | Moving and bumping | parallel | cloud | T-004 | review |
| T-007 | The basic attack | parallel | cloud | T-004 | merged |
| T-008 | Network messages, version 1 | parallel | cloud | T-003, T-004 | merged |
| T-009 | Test network with delay and loss | parallel | cloud | none | merged |
| T-010 | The tick loop | serial | cloud | T-005, T-006, T-007 | todo |
| T-011 | Record and verify a match | serial | cloud | T-010 | todo |
| T-012 | A real server and two test clients | serial | cloud | T-008, T-009, T-010, T-011 | todo |
| T-013 | Watch a match in a web page | parallel | cloud | T-011 | todo |
| T-014 | The Unity project | serial | pc | none | review |
| T-015 | Play the duel in Unity | serial | pc | T-012, T-014 | todo |
| T-016 | Prove Phase 1 | serial | pc | T-013, T-015 | todo |
| T-017 | Close a gap in the local test network | parallel | cloud | T-009 | merged |
| T-018 | Catch missing Unity references in the cloud | parallel | cloud | none | in flight |
