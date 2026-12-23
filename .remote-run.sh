export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
URL=https://github.com/Confluence-mgmt/project-relay.git
git fetch -q --depth=1 $URL claude/T-098-playtest && git checkout -q FETCH_HEAD -- Tools/Relay.Tools/Playtest
if [ "after" = before ]; then git fetch -q --depth=1 $URL claude/T-092-boxers-block && git rm -rq --cached Game Tools/Relay.Tools/Matrix && rm -rf Game Tools/Relay.Tools/Matrix && git checkout -q FETCH_HEAD -- Game Tools/Relay.Tools/Matrix; fi
grep 'Current = ' Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs
cat > Tools/Relay.Tools/Playtest/PressCount.cs <<'P'
using Relay.Sim;
namespace Relay.Tools.Playtest
{
    public static class PressCount
    {
        public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> All = new();
        public static void Add(bool isPerson, string what) => All.AddOrUpdate((isPerson ? "person " : "bot    ") + what, 1, (_, n) => n + 1);
        public static void Read(WorldState world, TickData tick, bool[] person, bool[] wasBlocking, int?[] waiting)
        {
            foreach (var c in tick.Commands)
            {
                if (!(AbilitySlots.Of(c.Command.Verb) is AbilitySlot)) continue;
                Add(person[c.Command.Seat], world.Heroes[c.Command.Seat].IsAlive ? "1 pressed" : "1 pressed dead");
            }
            foreach (var c in tick.CastRefusals) Add(person[c.Seat], "3 refused " + c.Reason);
            foreach (var c in tick.CastRefusals)
            {
                if (c.Reason != CastRefusalReason.NotReady) continue;
                var hero = world.Heroes[c.Seat];
                foreach (var q in tick.Commands)
                    if (q.Command.Seat == c.Seat && q.Command.Sequence == c.Sequence && AbilitySlots.Of(q.Command.Verb) is AbilitySlot s)
                    {
                        var ability = hero.Def.Ability(s)!;
                        var state = hero.Abilities[(int)s];
                        int since = state.NextChargeTick == 0 ? -1 : world.Tick - 1 - (state.NextChargeTick - ability.CooldownTicks);
                        int left = state.NextChargeTick - world.Tick + 1;
                        Add(person[c.Seat], "6 notready " + (state.NextChargeTick == 0 ? "locked" : hero.Cast?.Slot == s ? "same button, its cast runs" : left <= 30 ? "less than 1 s too early" : since <= 30 ? "pressed again within 1 s" : hero.Cast.HasValue ? "another cast runs, much too early" : "much too early"));
                    }
            }
            foreach (var e in tick.Events) if (EntityIds.IsHero(e.SourceId) && e.Kind == SimEventKind.CastStarted) Add(person[e.SourceId - 1], "2 cast");
            foreach (var hero in world.Heroes)
            {
                int? now = hero.BufferedCast?.Sequence;
                if (now.HasValue && now != waiting[hero.Seat]) Add(person[hero.Seat], "4 began to wait");
                if (waiting[hero.Seat] is int was && was != now && !System.Linq.Enumerable.Any(tick.Events, e => e.Kind == SimEventKind.CastStarted && e.SourceId == hero.EntityId))
                    Add(person[hero.Seat], "5 waited in vain " + (System.Linq.Enumerable.Any(tick.CastRefusals, r => r.Seat == hero.Seat && r.Sequence == was) ? "refused" : !hero.IsAlive ? "died" : now.HasValue ? "replaced" : "stopped"));
                waiting[hero.Seat] = now;
            }
        }
    }
}
P
python3 - <<'P'
p='Tools/Relay.Tools/Playtest/FeelMatch.cs'; s=open(p).read()
a="""            public void After(WorldState world, TickData tick)
            {
"""
assert s.count(a)==1
s=s.replace(a,"            private readonly int?[] _waits = new int?[WorldState.SeatCount];\n"+a+"                PressCount.Read(world, tick, Record.IsPerson, null!, _waits);\n")
open(p,'w').write(s)
p='Tools/Relay.Tools/Playtest/PlaytestCommand.cs'; s=open(p).read()
a='            foreach (string line in sheet.Lines()) _out.WriteLine(line);\n            return Fine;'
assert s.count(a)==1
s=s.replace(a,'            foreach (string line in sheet.Lines()) _out.WriteLine(line);\n            foreach (var pair in PressCount.All.OrderBy(q => q.Key)) _out.WriteLine($"PRESS {pair.Key} {pair.Value}");\n            return Fine;')
open(p,'w').write(s)
P
grep -rn "MatrixCommand()" Tools/Relay.Tools/*.cs | head
grep -q PlaytestCommand Tools/Relay.Tools/Program.cs || sed -i 's/new Matrix.MatrixCommand()/new Matrix.MatrixCommand(), new Playtest.PlaytestCommand()/; s/new MatrixCommand()/new MatrixCommand(), new Playtest.PlaytestCommand()/' Tools/Relay.Tools/Program.cs
dotnet build Tools/Relay.Tools -c Release --nologo -v quiet 2>&1 | grep -E "error|Elapsed" | sort -u | head -20
dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll playtest 10
