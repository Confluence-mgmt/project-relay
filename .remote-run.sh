export PATH="$HOME/.dotnet:$PATH"
cat > /tmp/exp.py <<'P'
import sys
S='Game/Packages/com.relay.core/Runtime/Sim/'
def sub(f,a,b,n=1):
    s=open(S+f).read(); assert s.count(a)>=1,(f,a); open(S+f,'w').write(s.replace(a,b) if n==0 else s.replace(a,b,n))
for v in sys.argv[1].split('+'):
    if v=='burn':  # League's Swiftplay: 3.3% of max HP every 2 s. Here gates only, from 11:00, gone at 12:00
        sub('Lanes/StructureState.cs','            IsEscorted = isEscorted;\n','            if (Kind == UnitKind.Gate && Hp > 0 && tick >= 19_800 && tick < 27_000 && tick % 60 == 0) Hp = Math.Max(0, Hp - numbers.MaxHp * 33 / 1_000);\n            IsEscorted = isEscorted;\n')
    elif v=='rams': # a ram in every wave from 5:00 instead of every second from 10:00
        sub('Match/WaveSchedule.cs','FirstRamTick = 10 * 60','FirstRamTick = 5 * 60')
        sub('Match/WaveSchedule.cs','% (2 * PeriodTicks)','% PeriodTicks')
    elif v=='frenzy': # minions of the killers within 15 m of the fallen hero do double damage to minions and structures for 15 s
        sub('World/Minion.cs','        public Direction Facing { get; set; }\n','        public Direction Facing { get; set; }\n        public int FrenzyUntil { get; set; }\n')
        sub('Loop/Stages/Lanes/LaneStage.cs','        public void AfterHits(WorldState world, TickData tick)\n        {\n','''        private static int Frenzied(WorldState world, int id, int damage, int targetId)
        {
            int at = world.IndexOfMinion(id);
            return at >= 0 && !EntityIds.IsHero(targetId) && world.Tick < world.Minions[at].FrenzyUntil ? 2 * damage : damage;
        }

        public void AfterHits(WorldState world, TickData tick)
        {
            foreach (var death in tick.Deaths)
            {
                if (death.Kind != UnitKind.Hero) continue;
                for (int i = 0; i < world.Minions.Length; i++)
                    if (world.Minions[i].Team != death.Team && Ranges.InRange(world.Minions[i].Place, death.Place, 15_000)) world.Minions[i].FrenzyUntil = world.Tick + 450;
            }
''')
        sub('Loop/Stages/Lanes/LaneStage.cs','what.Damage','Frenzied(world, me.Id, what.Damage, what.TargetId)',0)
    elif v=='slow': # from 12:00 a fountain heals 4% a second instead of 20
        sub('Lanes/FountainRules.cs','maxHp * HealPercent / 100','maxHp * (tick >= 21_600 ? 2 : HealPercent) / 100')
    elif v=='dry': # diagnosis: from 12:00 no fountain heals
        sub('Lanes/FountainRules.cs','if (unit.Team != owner) return new FountainPulse(0, Damage);','if (unit.Team != owner) return new FountainPulse(0, Damage);\n            if (tick >= 21_600) return default;')
    elif v=='softcore': # diagnosis: the core shoots half as hard
        sub('Lanes/LaneNumbers.cs','new LaneNumbers(4_500, 175,','new LaneNumbers(4_500, 88,')
    elif v=='allburn': # League exactly: from 13:00 what can be hurt loses 3.3% every 2 s, the core too once a gate is down
        sub('Lanes/StructureState.cs','            if (Hp == 0 || tick >= MatchClock.OvertimeTick) return','            if (!IsImmune && Hp > 0 && tick >= 23_400 && tick % 60 == 0) Hp = Math.Max(0, Hp - numbers.MaxHp * 33 / 1_000);\n            if (Hp == 0 || tick >= MatchClock.OvertimeTick) return')
    elif v!='base': raise SystemExit(v)
P
for v in burn+slow burn+slow+rams base; do
git checkout -q -- Game; python3 /tmp/exp.py $v || exit 1
dotnet build Tools/Relay.Tools -c Release --nologo -v q | grep -E "error|rror\(s\)"
for s in "regular regular" "strong regular"; do set -- $s; echo "#### $v: $1 v $2"; dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll match --count 200 --skill $1 --against $2 | sed -n 1,24p; done; done
