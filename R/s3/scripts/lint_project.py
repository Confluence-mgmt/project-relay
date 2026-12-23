#!/usr/bin/env python3
"""Checks the ticket files and looks for secrets. Run by scripts/check.sh."""
import fnmatch, re, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
STATES = {"todo", "in flight", "review", "merged", "parked"}
FIELDS = ["User", "Lane", "Machine", "Spec", "Owns", "Stays out of", "Blocked by", "Done when", "Must-hold"]
SECRETS = [r"ghp_[A-Za-z0-9]{30,}", r"github_pat_[A-Za-z0-9_]{30,}", r"AKIA[0-9A-Z]{16}", r"sk-[A-Za-z0-9_-]{24,}",
           r"-----BEGIN [A-Z ]*PRIVATE KEY-----", r"xox[bap]-[A-Za-z0-9-]{20,}", r"<SerialHash|<UnityLicense|UNITY_SERIAL\s*="]


def field(text, name):
    m = re.search(rf"^\*\*{re.escape(name)}:\*\*(.*?)(?=^\*\*[A-Z][^*\n]*:\*\*|\Z)", text, re.S | re.M)
    return m.group(1).strip() if m else None


def overlap(a, b):
    """Two owned patterns clash when one can contain the other."""
    def base(p): return re.split(r"[*?\[]", p)[0]
    # Unity keeps .meta and .rsp files beside the source. Owning those is not owning the source.
    for side in (".meta", ".rsp"):
        if a.endswith(side) != b.endswith(side): return False
    if fnmatch.fnmatch(a, b) or fnmatch.fnmatch(b, a): return True
    if "*" in a and "*" in b: return base(a).startswith(base(b)) or base(b).startswith(base(a))
    return a == b


def lint_tickets(folder):
    errors, tickets = [], {}
    for f in sorted(folder.glob("T-*.md")):
        text, tid = f.read_text(encoding="utf-8"), f.stem[:5]
        if not re.match(rf"## {tid} \S", text): errors.append(f"{f.name}: first line must be '## {tid} <name>'")
        vals = {n: field(text, n) for n in FIELDS}
        errors += [f"{f.name}: missing field '{n}'" for n, v in vals.items() if not v]
        if any(not v for v in vals.values()): continue
        if vals["Lane"].split()[0] not in ("parallel", "serial"): errors.append(f"{f.name}: Lane must be parallel or serial")
        if vals["Machine"].split()[0] not in ("cloud", "pc"): errors.append(f"{f.name}: Machine must be cloud or pc")
        if "`" not in vals["Done when"]: errors.append(f"{f.name}: 'Done when' names no test")
        tickets[tid] = dict(owns=re.findall(r"`([^`]+)`", vals["Owns"]), after=set(re.findall(r"T-\d{3}", vals["Blocked by"])))
        if not tickets[tid]["owns"]: errors.append(f"{f.name}: Owns lists no path")
    index = {}
    for line in (folder / "README.md").read_text(encoding="utf-8").splitlines():
        m = re.match(r"\|\s*(T-\d{3})\s*\|.*\|\s*([^|]+?)\s*\|\s*$", line)
        if m:
            index[m.group(1)] = m.group(2)
            if m.group(2) not in STATES: errors.append(f"index: {m.group(1)} has unknown state '{m.group(2)}'")
    errors += [f"index and files disagree about {t}" for t in sorted(set(index) ^ set(tickets))]
    for t, d in tickets.items():
        errors += [f"{t}: blocked by unknown ticket {b}" for b in sorted(d["after"] - set(tickets))]

    def before(t, seen):
        for b in tickets.get(t, {}).get("after", ()):
            if b not in seen: seen.add(b); before(b, seen)
        return seen
    order = {t: before(t, set()) for t in tickets}
    errors += [f"{t}: blocked by itself in a circle" for t in tickets if t in order[t]]
    ids = sorted(tickets)
    for i, a in enumerate(ids):
        for b in ids[i + 1:]:
            if a in order[b] or b in order[a] or "merged" in (index.get(a), index.get(b)): continue
            hits = [f"{x} / {y}" for x in tickets[a]["owns"] for y in tickets[b]["owns"] if overlap(x, y)]
            if hits: errors.append(f"{a} and {b} can run together but both own: {'; '.join(hits)}")
    return errors, len(tickets)


def lint_secrets():
    files = subprocess.run(["git", "ls-files", "-co", "--exclude-standard", "-z"], cwd=ROOT, capture_output=True, check=True).stdout.decode().split("\0")
    bad = []
    for name in filter(None, files):
        p = ROOT / name
        if name == "scripts/lint_project.py" or not p.is_file() or p.stat().st_size > 2_000_000: continue
        text = p.read_text(encoding="utf-8", errors="ignore")
        bad += [f"{name}: looks like it holds a secret" for s in SECRETS if re.search(s, text)]
    return bad


if __name__ == "__main__":
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "docs" / "tickets"
    errors, count = lint_tickets(folder)
    errors += lint_secrets()
    for e in errors: print("  problem:", e)
    if errors: sys.exit("check: FAILED (project rules)")
    print(f"  {count} tickets in order, no secrets found")
