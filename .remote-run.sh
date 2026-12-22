set -e
export PATH="$HOME/.dotnet:$PATH"
b() { dotnet build Tools/Relay.Tools -c Release --nologo -v q | grep -E "error|rror\(s\)"; }
m() { dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll ab "$@"; }
b; m 100 0 regular 0 1 2 3 4 5
cat > /tmp/pace.py <<'P'
import re
S='Game/Packages/com.relay.core/Runtime/Sim/'
def sub(f,*prs):
    s=open(S+f).read()
    for a,b in prs:
        assert a in s,(f,a); s=s.replace(a,b)
    open(S+f,'w').write(s)
sub('Match/RespawnRules.cs',('BaseSeconds = 5','BaseSeconds = 8'),('MaxSeconds = 15','MaxSeconds = 25'),('= 90 * Sim','= 45 * Sim'))
sub('Lanes/LaneNumbers.cs',('new LaneNumbers(3_000, 145','new LaneNumbers(2_400, 145'))
sub('Match/RankRules.cs',('HpPerRank = 25','HpPerRank = 40'),('DamageBpPerRank = 200','DamageBpPerRank = 300'),('return Math.Min(MaxRank, earnedGold / GoldPerRank);','int r = 0; foreach (int g in new[] { 250, 600, 1050, 1600, 2250, 3000 }) if (earnedGold >= g) r++; return r;'),('private const int GoldPerRank = 400;',''))
P
python3 /tmp/pace.py; b; echo "## pace numbers"; m 100 0 regular 0 1 2 3 4 5
