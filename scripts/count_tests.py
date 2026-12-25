#!/usr/bin/env python3
"""Stops the check when tests quietly do not run. The numbers are in scripts/test-counts.txt.
  count_tests.py dotnet LOG    after "dotnet test": did every test project of the repo run enough? (scripts/check.sh)
  count_tests.py FOLDER        runs the Python tests of this folder, and counts them (.github/workflows/check.yml)"""
import re, subprocess, sys, unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
FILE = "scripts/test-counts.txt"


def read_numbers(text):
    lines = [line.split() for line in text.splitlines() if line.strip() and not line.startswith("#")]
    return {name: int(number) for name, number in lines}


def problem(name, ran, numbers):
    if name not in numbers: return f"{name} ran {ran} tests and has no number in {FILE}. Give it one"
    if numbers[name] < 1: return f"{name} has the number {numbers[name]} in {FILE}. That would never notice anything"
    if ran == 0: return f"{name} ran NO tests, and it should run at least {numbers[name]}"
    if ran < numbers[name]: return f"{name} ran only {ran} tests, and it should run at least {numbers[name]}. Fewer on purpose? Then lower the number in {FILE}"


def check_dotnet(log, projects, folders, runners, numbers):
    """projects and folders: all with tests in the repo. runners: the text of whatever runs the Python tests."""
    ran = dict.fromkeys(projects, 0)
    for passed, name in re.findall(r"^\s*Passed! .*?Passed:\s*(\d+),.* - (\S+)\.dll\b", log, re.M): ran[name] = ran.get(name, 0) + int(passed)
    problems = [problem(name, count, numbers) for name, count in sorted(ran.items())]
    for folder in sorted(folders):
        if folder not in numbers: problems.append(f"{folder} has Python tests and no number in {FILE}. Give it one")
        if f"count_tests.py {folder}\n" not in runners: problems.append(f"{folder} has Python tests that nobody runs. Put it into .github/workflows/check.yml")
    problems += [f"{name} has a number in {FILE} and is not in the repo any more. Take it out" for name in sorted(set(numbers) - set(ran) - set(folders))]
    return [p for p in problems if p]


def main(what, *rest):
    numbers = read_numbers((ROOT / FILE).read_text(encoding="utf-8"))
    if what == "dotnet":
        files = [Path(f) for f in subprocess.run(["git", "ls-files"], cwd=ROOT, capture_output=True, text=True, check=True).stdout.splitlines()]
        projects = {f.stem for f in files if f.suffix == ".csproj" and "Microsoft.NET.Test.Sdk" in (ROOT / f).read_text(encoding="utf-8")}
        folders = {f.parent.as_posix() for f in files if f.match("test_*.py")}
        runners = "".join((ROOT / f).read_text(encoding="utf-8") for f in (".github/workflows/check.yml", "scripts/check.sh"))
        problems = check_dotnet(Path(rest[0]).read_text(encoding="utf-8", errors="replace"), projects, folders, runners, numbers)
    else:
        sys.path.insert(0, str(ROOT / what))
        result = unittest.TextTestRunner().run(unittest.defaultTestLoader.discover(str(ROOT / what)))
        if not result.wasSuccessful(): return 1
        found = problem(what, result.testsRun - len(result.skipped), numbers)
        problems = [found] if found else []
    for p in problems: print(f"tests: {p}")
    return 1 if problems else 0


if __name__ == "__main__":
    if len(sys.argv) < 2: sys.exit(__doc__)
    sys.exit(main(*sys.argv[1:]))
