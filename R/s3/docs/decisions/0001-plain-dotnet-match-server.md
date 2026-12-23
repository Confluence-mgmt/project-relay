# 0001: Should the match server be a Unity player or a plain .NET program?

**Status:** accepted by Michael, 22 December 2026

## The question

Section 34 asks for a Unity Linux Dedicated Server player. The loop has to build and test matches in
the cloud around the clock, where there is no signed-in Unity editor.

## Options

| | Unity server player | Plain .NET 10 program |
|---|---|---|
| What it is | The Unity project built for Linux without graphics | A console program that hosts the same simulation code |
| What can go wrong | Every server build needs a licensed editor, so work stops when the PC is off | Anything Unity would supply (navigation bake, native Steam plugin loading) has to work without it |
| Cost to build and keep | Slower builds, larger server | Small. The simulation is already required to have no Unity in it |

## The choice

Plain .NET. The spec already keeps the simulation free of Unity and takes collision from baked data, so
the server needs nothing from the engine. Every rule, match and network test can run in the cloud.

## What would change it

Steam Networking Sockets failing to load or authenticate in a plain .NET process on Linux (tested in
Phase 2), or game logic that turns out to need the engine.
