#!/bin/bash
f() { grep -v "Determining\|restored\|^   at System\|Skipped" | grep "error\|Passed!\|Failed\|FAIL\|Assert\|Expected\|Actual\|line \|↓\|↑" | sort -u | head -${1:-60}; }
dotnet test Tests/Relay.Protocol.Tests 2>&1 | f
dotnet test Tests/Relay.Client.Tests 2>&1 | f
dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName!~BotLevel" 2>&1 | f 90
