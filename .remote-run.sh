cat > /tmp/br.py <<'P'
import subprocess,re
from pathlib import Path
R=Path("Game/Assets/Relay/Runtime")
B=[("Look/PartPen.cs","where.x + part.Left * one, x2","where.x + part.Left, x2"),
("Look/PartPen.cs","fit = Mathf.Min(1f, Mathf.Min(","fit = Mathf.Max(1f, Mathf.Min("),
("Look/PartPen.cs","areLettersOld = true;","areLettersOld = false;"),
("Look/PartPen.cs","if (textCount < lastTexts && text.IsSame(texts[textCount]))","if (textCount < lastTexts && text.Text == texts[textCount].Text)"),
("Look/PartPen.cs","Pixels == other.Pixels && ",""),
("Look/PartPen.cs","Color32 high = Of(above)","Color32 high = Of(Color.white)"),
("Look/PartPen.cs","        private const int SmallestPixels = 10;","        private const int SmallestPixels = 6;"),
("Look/PartPen.cs","|| !shader.isSupported",""),
("Look/PartPen.cs","            if (quads > room) Grow();","            Grow();"),
("Look/ConsolePainter.cs","area.yMax - 1080f * one","area.y"),
("Look/ConsolePainter.cs","if (button.State == ButtonState.Held) pen.Fill","if (false) pen.Fill"),
("Look/ConsolePainter.cs","Wait = isWaiting ? Mathf.Max(0.001f, button.WaitPart) : 0f","Wait = 0f"),
("Look/DressedConsole.cs","1.125f * one","one"),
("Look/DressedConsole.cs","Mathf.Min(SmallestScale, 1.125f * one)","SmallestScale"),
("Look/DressedConsole.cs","Mathf.Max(State.Hp, State.WasHp - LossPerSecond * State.MaxHp * Time.unscaledDeltaTime)","State.Hp"),
("Look/DressedConsole.cs","Mathf.Min(State.MaxHp, Mathf.Max(","(Mathf.Max(State.WasHp, "),
("Look/DressedConsole.cs","!button.IsReady ? ButtonState.Waiting : button.IsHeld ? ButtonState.Held","!button.IsReady ? ButtonState.Waiting : false ? ButtonState.Held"),
("Look/DressedConsole.cs","button.IsLocked ? ButtonState.Locked : button.IsMissing","button.IsMissing"),
("Look/DressedConsole.cs","State.IsHomeShown = isMatch","State.IsHomeShown = true"),
("Look/DressedConsole.cs","if (!ReferenceEquals(name, face))","if (true)"),
("Look/DressedConsole.cs","if (ReferenceEquals(session.Own.Kit, kit)) return;",""),
("Look/DressedConsole.cs","session.Own.Shield) : (0f","0) : (0f"),
("Interface/FightConsole.cs","            Height = DressedConsole.Tall * scale / unit;\n",""),
("Interface/FightConsole.cs","            dressed = null;\n            Height = Plain;","            dressed = null;"),
("Interface/FightConsole.cs","public FightConsole() => Height = Plain;","public FightConsole() { if (Height == 0f) Height = Plain; }"),
("Interface/FightConsole.cs","if (wasWaiting[slot] && !isWaiting)","if (false)"),
("Interface/FightConsole.cs","                DrawDressed(pen, area, session, bars, panel);\n                return;","                DrawDressed(pen, area, session, bars, panel);"),
("Duel/DuelScreen.cs","if (launch.HasNewLook) Dress();","Dress();"),
("Duel/DuelScreen.cs","            hud.Console.Destroy();\n",""),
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
