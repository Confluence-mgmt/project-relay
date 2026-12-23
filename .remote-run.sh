pip install numpy scipy pillow 2>&1 | tail -1
python3 -m unittest discover Tools/animation/tests 2>&1 | tail -12 | cut -c1-300
python3 -m unittest discover Tools/effects/tests 2>&1 | tail -12 | cut -c1-300
dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --logger "console;verbosity=normal" > t.log 2>&1; grep -A9 -E "^  Failed |error CS" t.log | cut -c1-250 | head -120; grep -E "Passed:|Failed:" t.log
