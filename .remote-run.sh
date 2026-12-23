python3 -m pip install --break-system-packages --quiet numpy==2.5.3 pillow scipy
python3 Tools/animation/braum/moves.py check | tail -1; python3 -m unittest discover Tools/animation/braum/tests 2>&1 | tail -3
