"""python make.py <folder> [name ...]     builds the things of the world and says how many triangles each has. minions.py, gates.py and beasts.py hold them."""
import os, sys, time
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from world import beasts, gates, minions

def everything():
    """Name to a function that builds it. One name for each file."""
    made = {f"{k}-{team}": (lambda f=f, team=team: f(team)) for k, f in minions.ALL.items() for team in ("blue", "red")}
    return made | {f"{k}-{team}-{state}": (lambda f=f, team=team, state=state: f(team, state)) for k, f in gates.ALL.items() for team in ("blue", "red") for state in ("whole", "damaged")} | beasts.ALL

if __name__ == "__main__":
    folder, *names = sys.argv[1:]; made = everything()
    for n in made:
        if not names or any(n.startswith(x) for x in names): t0 = time.time(); t = made[n]().save(folder); P = t.out["points"]; print(f"{n:16} {t.tris:5} triangles, {P[:, 2].max():.2f} m high, {P[:, 0].max() - P[:, 0].min():.2f} wide, {time.time() - t0:.1f} s", flush=True)
