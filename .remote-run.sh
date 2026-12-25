cat > /tmp/br.py <<'P'
import subprocess,re
from pathlib import Path
R=Path("Game/Assets/Relay/Runtime")
B=[("Look/PartPen.cs","Pixels == other.Pixels && ",""),
("Look/ConsolePainter.cs","if (button.State == ButtonState.Held) pen.Fill","if (button.Charges > 99) pen.Fill"),
("Look/DressedConsole.cs","1.125f * one","one"),
("Look/DressedConsole.cs","Mathf.Max(State.Hp, State.WasHp - ","Mathf.Max(State.WasHp, State.WasHp - "),
("Interface/FightConsole.cs","if (wasWaiting[slot] && !isWaiting)","if (slot > 9)"),
]
def t():
    b=subprocess.run("dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet",shell=True,capture_output=True,text=True)
    if b.returncode: return "BUILD "+next((l for l in b.stdout.split("\n") if "error" in l),"")[-160:]
    o=subprocess.run("dotnet test Tests/Unity/Relay.Game.CloudTests --no-build -- NUnit.Where=\"namespace=Relay.Game.Tests and (class=~DressedConsole or class=~NewPen)\"",shell=True,capture_output=True,text=True).stdout
    return " ".join(sorted(set(re.findall(r"^\s+Failed (\w+)",o,re.M)))) or "NOT SEEN "+o[-200:].replace("\n"," ")
print("none:",t(),flush=True)
for f,a,b in B:
    p=R/f; s=p.read_text()
    if s.count(a)!=1: print("?",f,a,s.count(a)); continue
    p.write_text(s.replace(a,b)); print(f"{b[:70]!r}: {t()}",flush=True); p.write_text(s)
P
python3 /tmp/br.py
