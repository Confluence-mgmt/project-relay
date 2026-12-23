python3 -m pip install --break-system-packages --quiet numpy==2.5.3 pillow scipy 2>&1 | tail -1
grep -c "r: new AbilityDef" Game/Packages/com.relay.core/Runtime/Sim/Heroes/Braum/BraumKit.cs
for d in animation effects; do python3 -m unittest discover Tools/$d/braum/tests 2>&1 | grep -E '^(FAIL|ERROR|OK|Ran|FAILED|[A-Za-z]+Error)'; done; true
