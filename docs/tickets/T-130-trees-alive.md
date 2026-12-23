## T-130 Skill trees alive in the match

**User:** At 2:00 I choose who I am, and from then on I fight differently.

**Lane:** serial

**Machine:** cloud

**Spec:** 11, `docs/design/TREES.md`, RULINGS R105, R106, R123

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/**`, `Game/Packages/com.relay.protocol/**`, `Game/Packages/com.relay.client/**`, `Server/Relay.Server/**` and the tests beside them

**Stays out of:** Unity, but for `Specs/MatchSpecs.cs`, which reads the match for T-134, and one line of `Duel/HeroKit.cs`

**Blocked by:** T-110, T-118, T-122, T-123, T-127, T-124

**Done when:**
1. The choice travels, stays secret until 2:15 and 6:15, and the left one is taken without a choice. → `TreesAliveTests.Chosen_and_secret`
2. Every spec of Jinwoo, Braum and Kite works in a whole match, copy, checksum and replay with it. → `SpecEffectTests`, `SpecMatchTests`, `BotChoiceTests`
3. No spec outside 40 to 60 of 100 in 3v3. → `docs/design/TREES.md`, "Alive since T-130"

**Must-hold:** 1, 2
