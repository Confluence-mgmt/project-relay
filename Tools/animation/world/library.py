"""Which file holds the moves of which thing."""
import beasts, minions, structures

HOME = dict(fighter=minions, archer=minions, ram=minions, gate=structures, core=structures, smith=beasts, fang=beasts, shell=beasts, ember=beasts)
def moves(name, body, Z): kind = name.split("-")[0]; return HOME[kind].moves(kind, body, Z)
