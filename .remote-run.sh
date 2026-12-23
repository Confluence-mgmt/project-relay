python3 -m pip install --break-system-packages --quiet numpy==2.5.3 pillow scipy
export PYTHONUNBUFFERED=1
python3 -c "
import sys; sys.path.insert(0,'Tools/animation/mira'); import motion; print(*motion.ALL)" | tr ' ' '\n' | xargs -P4 -I{} sh -c 'python3 Tools/animation/mira/moves.py check {} > /tmp/c_{}.txt 2>&1; true'
cat /tmp/c_*.txt | grep -v "s moves:" | cut -c1-240
