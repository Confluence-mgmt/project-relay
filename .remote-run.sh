export DOTNET_NOLOGO=1
K=Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs
pip install numpy scipy pillow 2>&1 | tail -1
#python3 -m unittest discover Tools/animation/tests 2>&1 | tail -15 | cut -c1-300
#python3 -m unittest discover Tools/effects/tests 2>&1 | tail -15 | cut -c1-300
for kit in old new; do
  if [ $kit = new ]; then
    sed -i 's/windowTicks: 6,/windowTicks: 75,/; s/releaseTick: 27/releaseTick: 12/; s/firstTick: 6, ticks: 18/firstTick: 3, ticks: 9/; s/controlTick: 45/controlTick: 24/; s/controlTick: 0,/controlTick: 75, walkingBp: 5_000,/; s/widthMm: 2_500/widthMm: 2_000/' $K; git diff --stat $K
    #    python3 -m unittest discover Tools/animation/tests 2>&1 | tail -15 | cut -c1-300
    #    python3 -m unittest discover Tools/effects/tests 2>&1 | tail -15 | cut -c1-300
  fi
  echo "=== $kit"; dotnet test Tests/Unity/Relay.Game.CloudTests --nologo -c Release --logger "console;verbosity=normal" > t.log 2>&1
  grep -A9 -E "^  Failed " t.log | cut -c1-260 | head -150; grep -E "error|Total tests|Passed:|Failed:|six Jin" t.log | sort -u | cut -c1-240 | head -20
done
