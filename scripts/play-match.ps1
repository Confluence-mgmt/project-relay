# Play a whole match on this PC, in one window: minions, gates, camps, gold and an end. Double-click scripts\play-match.cmd, or run:
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1 -RealKit      Dragon Kick from 01:30, as in a real match
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1 -Bots beginner   or regular, strong, none. Regular is the usual one
# It is play-duel.ps1 with another map, so building, starting and stopping are the same. The other five heroes are
# bots. With a server that has none yet (ticket T-081) they stand still, and this window says so.
[CmdletBinding()]
param([switch]$Rebuild, [switch]$BuildOnly, [switch]$RealKit, [switch]$NoPause,
    [ValidateSet('regular', 'beginner', 'strong', 'none')][string]$Bots = 'regular')

& (Join-Path $PSScriptRoot 'play-duel.ps1') -WholeMatch @PSBoundParameters
exit $LASTEXITCODE
