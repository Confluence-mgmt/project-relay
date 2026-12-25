# Play a whole match on this PC, in one window: minions, gates, camps, gold and an end. Double-click scripts\play-match.cmd, or run:
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1 -RealKit      Dragon Kick from 01:30, as in a real match
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1 -Bots regular    or strong, or none. Beginner is the usual one
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1 -Hero kite       or braum, sable, vex, mira. Jinwoo is the usual one
#   powershell -ExecutionPolicy Bypass -File scripts\play-match.ps1 -Name Jo         what the others call you
# It is play-duel.ps1 with another map, so building, starting and stopping are the same. The other five heroes are bots.
[CmdletBinding()]
param([switch]$Rebuild, [switch]$BuildOnly, [switch]$RealKit, [switch]$Test, [switch]$NoPause,
    [ValidateSet('beginner', 'regular', 'strong', 'none')][string]$Bots = 'beginner',
    [ValidateSet('jinwoo', 'braum', 'kite', 'sable', 'vex', 'mira')][string]$Hero = 'jinwoo',
    [string]$Name = '')

& (Join-Path $PSScriptRoot 'play-duel.ps1') -WholeMatch @PSBoundParameters
exit $LASTEXITCODE
