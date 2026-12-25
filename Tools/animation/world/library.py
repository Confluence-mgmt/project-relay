"""Which file holds the moves of which thing."""
import beasts, minions, structures

HOME = dict(fighter=minions, archer=minions, ram=minions, gate=structures, core=structures, smith=beasts, fang=beasts, shell=beasts, ember=beasts)
def moves(name, body, Z): kind, team = (name.split("-") + [""])[:2]; return structures.moves(kind, body, Z, team) if HOME[kind] is structures else HOME[kind].moves(kind, body, Z)
