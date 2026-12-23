# Play a whole match on this PC, in one window: minions, gates, camps, gold and an end. Double-click scripts\play-match.cmd, or run:
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1 -RealKit      Dragon Kick from 01:30, as in a real match
# It is play-duel.ps1 with another map, so building, starting and stopping are the same. The other five heroes stand still until
# the server has bots for them (ticket T-081).
[CmdletBinding()]
param([switch]$Rebuild, [switch]$BuildOnly, [switch]$RealKit, [switch]$NoPause)

& (Join-Path $PSScriptRoot 'play-duel.ps1') -WholeMatch @PSBoundParameters
exit $LASTEXITCODE
