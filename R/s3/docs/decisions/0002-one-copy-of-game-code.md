# 0002: How do Unity and .NET share the same game code?

**Status:** accepted (orchestrator default, 22 December 2026)

## The question

The client, the server and the tests must run identical rules. Unity wants source inside its project.

## Options

| | Source in Unity packages, .NET projects point at it | Build a DLL and copy it into Unity |
|---|---|---|
| What it is | Files live in `Game/Packages`, `Core/*.csproj` compiles them in place | .NET builds first, the result is committed or copied |
| What can go wrong | Code must stay within C# 9 and .NET Standard 2.1 | A stale DLL runs old rules without anyone noticing |
| Cost to build and keep | Low, nothing to copy | A copy step on every change |

## The choice

Source in Unity packages. There is only ever one copy, and the .NET projects pin the language level so
code Unity cannot compile fails in the cloud first.

## What would change it

Unity compiling the same source differently enough to break matching checksums.
