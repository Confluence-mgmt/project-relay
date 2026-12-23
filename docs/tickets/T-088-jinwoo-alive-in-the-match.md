## T-088 Jinwoo alive in the match

**User:** In my match Jinwoo is the real Jinwoo, with his stance, punches and fire, and no longer a stand-in.

**Lane:** serial

**Machine:** pc

**Spec:** 12, 13, 18, 20, 36, `Tools/effects/README.md`, RULINGS R35, R49, R91, R98

**Owns:** `Game/Assets/Relay/**`, `Tests/Unity/**`

**Stays out of:** Rules, server, protocol

**Blocked by:** T-073, T-078

**Good to know:** the hook-up list with 13 points is in `Tools/effects/README.md`. Import as Generic, or his cloth bones are lost. Rows ending in `_hit`, `q_heavy` and `w_block` start only on the server's event. The basic attack's lunge is a blend by distance. Our own files may go in the repo, bought ones never. Friend or foe must show on the ground ring and bar, because his fire is red on both teams.

**Done when:**
1. Every move and effect plays from the match state, also when he is seen in the middle of a move. → `HeroViewTests.Joins_in_the_middle`
2. Hits, blocks and stuns are never shown on a guess. → `HeroViewTests.Only_what_the_server_said`
3. The build passes in real Unity (23 December: all shaders compile, both builds start). Pictures a second in the biggest fight are measured in the next batch run on the PC, without Michael. → PROGRESS.md
4. Michael judges him in the next big test (R111), not before.

**Must-hold:** 2
