cat > Tests/Relay.Tools.Tests/Duel/ZSeeds.cs <<'X'
using Relay.Content; using Relay.Protocol; using Relay.Sim; using Relay.Server; using Relay.Client; using Relay.DevNet;
namespace Relay.Tools.Tests { public class ZSeeds { [Fact] public void Z() { var bad=new List<string>(); int agree=0; for (ulong seed=1; seed<=150; seed++) {
 var m=new BotMatch(new MatchSettings{MatchId=7,Seed=seed,PracticeKit=true},seed,LinkConditions.Perfect,0,3); m.Play(); try { m.AssertAllAgree(); agree++; } catch (Exception) { }
 var miss=string.Concat(from s in new[]{0,3} from a in Enum.GetValues<AbilitySlot>() where m.Host.Tally.Casts(s,a)==0 select $"{s}{a}"); if (miss!=""||m.Host.Tally.Blocks(0)+m.Host.Tally.Blocks(3)==0||m.Host.Result!.Reason!=FinishReason.HeroDefeated) bad.Add($"{seed}:{miss}@{m.Host.World.Tick}"); }
 Console.WriteLine($"TR full {150-bad.Count} of 150, agree {agree}; not: {string.Join(" ",bad)}"); } } }
X
sed -n 1,30p Tests/Relay.Tools.Tests/Duel/DuelTests.cs | grep -E "^using|MatchId ="
T() { dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~ZSeeds" --logger "console;verbosity=detailed" 2>&1 | grep -E "TR |error" | awk '!s[$0]++' | cut -c1-1500; }
echo after; T
git fetch -q --depth 1 origin claude/T-103-every-press && git checkout -q FETCH_HEAD -- Game/Packages/com.relay.client
echo before; T
