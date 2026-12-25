import sys, unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import count_tests

NUMBERS = {"Relay.A.Tests": 10, "Relay.B.Tests": 2, "Tools/x/tests": 3}
RUNNERS = "run: python3 scripts/count_tests.py Tools/x/tests\n"


def line(name, passed): return f"Passed!  - Failed:     0, Passed: {passed:5}, Skipped:     0, Total: {passed:5}, Duration: 1 m 2 s - {name}.dll (net10.0)\n"


class CountTests(unittest.TestCase):
    def say(self, log, projects=("Relay.A.Tests", "Relay.B.Tests"), folders=("Tools/x/tests",), runners=RUNNERS, numbers=NUMBERS):
        return count_tests.check_dotnet(log, set(projects), set(folders), runners, numbers)

    def one(self, problems, *words):
        self.assertEqual(len(problems), 1, problems)
        for word in words: self.assertIn(word, problems[0])

    def test_enough(self):
        self.assertEqual(self.say("noise\n" + line("Relay.A.Tests", 10) + line("Relay.B.Tests", 900)), [])

    def test_a_project_that_runs_none(self):
        # What dotnet says then, and it ends well.
        self.one(self.say(line("Relay.A.Tests", 10) + "No test is available in /x/Relay.B.Tests.dll. Make sure that ...\n"), "Relay.B.Tests", "NO tests")

    def test_too_few(self):
        self.one(self.say(line("Relay.A.Tests", 9) + line("Relay.B.Tests", 2)), "Relay.A.Tests", "only 9", "at least 10")

    def test_a_new_project_without_a_number(self):
        self.one(self.say(line("Relay.A.Tests", 10) + line("Relay.B.Tests", 2) + line("Relay.C.Tests", 5), projects=("Relay.A.Tests", "Relay.B.Tests", "Relay.C.Tests")), "Relay.C.Tests", "no number")

    def test_a_project_that_is_gone(self):
        self.one(self.say(line("Relay.A.Tests", 10), projects=("Relay.A.Tests",)), "Relay.B.Tests", "not in the repo")

    def test_python(self):
        log = line("Relay.A.Tests", 10) + line("Relay.B.Tests", 2)
        self.one(self.say(log, runners=""), "Tools/x/tests", "nobody runs")
        self.one(self.say(log, folders=("Tools/x/tests", "Tools/y/tests"), runners=RUNNERS + "count_tests.py Tools/y/tests\n"), "Tools/y/tests", "no number")

    def test_a_number_that_never_notices(self):
        self.one(self.say(line("Relay.A.Tests", 10) + line("Relay.B.Tests", 2), numbers={**NUMBERS, "Relay.B.Tests": 0}), "Relay.B.Tests", "never notice")


if __name__ == "__main__":
    unittest.main()
