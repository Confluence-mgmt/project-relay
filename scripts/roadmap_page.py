#!/usr/bin/env python3
"""Builds the roadmap page from the repo's own files, so the page always shows the real state.
   python3 scripts/roadmap_page.py            writes artifacts/roadmap/index.html
Then publish that file to the artifact named in docs/LOOP.md."""
import json, re, subprocess
from datetime import datetime, timedelta, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
read = lambda p: (ROOT / p).read_text(encoding="utf-8")
plain = lambda s: re.sub(r"\s+", " ", re.sub(r"[`*]", "", s)).strip()
cells = lambda line: [plain(c) for c in line.strip().strip("|").split("|")]


def tickets():
    out, phase = [], None
    for line in read("docs/tickets/README.md").splitlines():
        if m := re.match(r"## Phase (\d+)", line): phase = int(m[1])
        if re.match(r"\|\s*T-\d{3}", line):
            tid, name, _, machine, after, state = cells(line)
            out.append(dict(id=tid, name=name, machine=machine, after=re.findall(r"T-\d{3}", after), state=state, phase=phase))
    return out


def phases():
    road = read("docs/ROADMAP.md")
    out = []
    for n, short, _, when in (cells(l) for l in road.splitlines() if re.match(r"\|\s*\d+\s*\|", l)):
        head = re.search(rf"^## Phase {n}: (.+)$", road, re.M)
        body = road[head.end():].split("\n## ")[0]
        finish = re.search(r"\*\*Finish line:\*\*(.+?)(?=\n\n|\Z)", body, re.S)
        # Test ids mean nothing to a reader of this page.
        text = re.sub(r"\s*\((?=[^)]*[TX]\d\d)[^)]*\)", "", plain(finish[1]))
        text = text[0].upper() + text[1:]
        waits = [plain(w) for w in re.findall(r"\*\*Waits for people:\*\*(.+?)(?=\n-|\n\n|\Z)", body, re.S)]
        # Work that has no ticket yet, one item per piece. Take an item out when its ticket is written.
        ahead = re.search(r"^\*\*Still ahead:\*\*(.+?)(?=\n\n|\Z)", body, re.S | re.M)
        ahead = [w.strip() for w in plain(ahead[1]).rstrip(".").split(";")] if ahead else []
        out.append(dict(ahead=ahead, n=int(n), name=plain(head[1]), short=short, when=when, finish=text, waits=waits,
                        done=bool(re.search(r"^\*\*Finished:\*\*", body, re.M))))
    return out


def waiting():
    part = read("QUESTIONS.md").split("## Waiting on you")[1].split("\n## ")[0]
    return [dict(q=c[1], why=c[2]) for c in map(cells, re.findall(r"^\|\s*\d+\s*\|.*$", part, re.M))]


now = datetime.now(timezone(timedelta(hours=-4)))
data = dict(tickets=tickets(), phases=phases(), waiting=waiting(),
            cases=int(re.search(r"^Acceptance cases passed: (\d+)", read("PROGRESS.md"), re.M)[1]),
            updated=f"{now.day} {now:%b %Y, %H:%M} La Paz time",
            commit=subprocess.run(["git", "rev-parse", "--short", "HEAD"], cwd=ROOT, capture_output=True, text=True, check=True).stdout.strip())
page = read("scripts/roadmap_template.html").replace("/*DATA*/null", json.dumps(data, ensure_ascii=False).replace("<", "\\u003c"))
out = ROOT / "artifacts/roadmap/index.html"
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(page, encoding="utf-8")
print(f"{out.relative_to(ROOT)}: {len(data['tickets'])} tickets, {len(data['phases'])} phases, {len(data['waiting'])} waiting on Michael")
