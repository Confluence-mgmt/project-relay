# Play the duel on this PC: a server and two game windows side by side, blue on the left and red on the right.
# Double-click scripts\play-duel.cmd, or run:
#   powershell -ExecutionPolicy Bypass -File scripts\play-duel.ps1
#   powershell -ExecutionPolicy Bypass -File scripts\play-duel.ps1 -Bot      one window, and a bot plays red
# The first run builds the game, which takes some minutes and needs Unity closed. After that only when something changed.
# Close the game windows to stop. Press Enter in both after a match to play again: a new server is always ready.
[CmdletBinding()]
param(
    # Play against the bot.
    [switch]$Bot,
    # Build the game again even if nothing seems to have changed.
    [switch]$Rebuild,
    # Build what is needed, see that the game starts, and stop.
    [switch]$BuildOnly,
    # Dragon Kick from 01:30 on, as in a real match. Without this it works from the start.
    [switch]$RealKit,
    # Do not wait for Enter after a problem.
    [switch]$NoPause,
    [ValidateRange(1024, 65535)]
    [int]$Port = 47600,
    # Path of Unity.exe, if it is not where Unity Hub puts it.
    [string]$Editor = $env:UNITY_EDITOR
)

. (Join-Path $PSScriptRoot 'unity-setup.ps1') -Editor $Editor -FunctionsOnly

$Artifacts = Join-Path $Root 'artifacts'
$GameFolder = Join-Path $Artifacts 'duel-win'
$Game = Join-Path $GameFolder 'Relay.exe'
$Stamp = Join-Path $Artifacts 'duel-win.built'
$Started = New-Object Collections.ArrayList

function Find-Dotnet {
    $places = @()
    $known = Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($known) { $places += $known.Path }
    foreach ($folder in $env:ProgramFiles, $env:LOCALAPPDATA, $env:USERPROFILE) {
        if (-not $folder) { continue }
        $places += Join-Path $folder 'dotnet\dotnet.exe'
        $places += Join-Path $folder 'Microsoft\dotnet\dotnet.exe'
        $places += Join-Path $folder '.dotnet\dotnet.exe'
    }
    foreach ($place in $places) {
        if ((Test-Path -LiteralPath $place -PathType Leaf) -and ((& $place --list-sdks) -match '^10\.')) { return $place }
    }
    return $null
}

# True when a file of the game is newer than the last build. The .meta files do not count: Unity writes them itself.
function Test-GameIsOld {
    if (-not (Test-Path -LiteralPath $Game) -or -not (Test-Path -LiteralPath $Stamp)) { return $true }
    $built = (Get-Item -LiteralPath $Stamp).LastWriteTimeUtc
    foreach ($folder in 'Assets', 'Packages') {
        $newer = Get-ChildItem -LiteralPath (Join-Path $Project $folder) -Recurse -File |
            Where-Object { $_.Extension -ne '.meta' -and $_.LastWriteTimeUtc -gt $built } | Select-Object -First 1
        if ($newer) { return $true }
    }
    return $false
}

function Build-Game {
    $version = Get-PinnedVersion
    $unity = Find-Editor $version $Editor
    Assert-ProjectClosed
    Assert-AssemblyReferences
    Write-Host "== build the game with Unity $version (some minutes, longer the first time)"
    # Start empty, and without the stamp, so a build that fails is never taken for a good one.
    if (Test-Path -LiteralPath $Stamp) { Remove-Item -LiteralPath $Stamp }
    if (Test-Path -LiteralPath $GameFolder) { Remove-Item -LiteralPath $GameFolder -Recurse -Force }
    [void](New-Item -ItemType Directory -Force -Path $GameFolder)
    $log = Join-Path $Artifacts 'duel-win.log'
    $code = Invoke-Unity $unity $log @('-quit', '-executeMethod', 'Relay.Game.Editor.WindowsBuild.BuildDuel', '-relayOutput', $Game)
    if ($code -ne 0 -or -not (Test-Path -LiteralPath $Game) -or -not (Test-Log $log 'Relay build: OK')) {
        Write-Host "  FAILED: exit code $code"
        Show-LogProblems $log
        throw 'The game could not be built.'
    }
    [IO.File]::WriteAllText($Stamp, 'The game in duel-win was built when this file was written.')
    Write-Host "  $Game"
}

# Starts a program and gives it back at once. With -Tied it ends when this script ends, however that happens:
# the server and the bot watch their input, which Windows closes together with this window.
function Start-Program([string]$Exe, [string[]]$Arguments, [switch]$Tied) {
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = $Exe
    if ($Tied) { $Arguments += '--child' }
    $info.Arguments = (@($Arguments | ForEach-Object { Format-Argument $_ }) -join ' ')
    $info.WorkingDirectory = $Root
    $info.UseShellExecute = $false
    $info.RedirectStandardInput = [bool]$Tied
    $process = [Diagnostics.Process]::Start($info)
    [void]$Started.Add($process)
    return $process
}

function Start-Window([int]$Seat, [string]$Name, [string]$Place, [int]$Width, [int]$Height) {
    return Start-Program $Game @('-relay-seat', "$Seat", '-relay-port', "$Port", '-relay-place', $Place,
        '-screen-fullscreen', '0', '-screen-width', "$Width", '-screen-height', "$Height",
        '-logFile', (Join-Path $Artifacts "duel-$Name.log"))
}

function Test-PortTaken {
    $open = [Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveUdpListeners()
    return [bool](@($open | Where-Object { $_.Port -eq $Port }).Count)
}

$failed = $false
try {
    [void](New-Item -ItemType Directory -Force -Path $Artifacts)
    if (Test-PortTaken) {
        throw "Port $Port is in use. A duel is probably still running: close its windows first, or add -Port 47601."
    }

    # The server is built here with the .NET 10 SDK. On a PC without it, a ready-made one in artifacts\duel-server is used.
    # It carries its own .NET. If it is older or newer than the game, joining is refused and the window says why.
    $dotnet = Find-Dotnet
    $ready = Join-Path $Artifacts 'duel-server'
    if ($dotnet) {
        $part = 'Relay.Server'
        if ($Bot) { $part = 'Relay.Tools' }
        $source = Join-Path (Join-Path $Root 'Server') 'Relay.Server'
        if ($Bot) { $source = Join-Path (Join-Path $Root 'Tools') 'Relay.Tools' }
        Write-Host '== build the server'
        $code = Invoke-Program $dotnet @('build', $source, '-c', 'Debug', '--nologo', '-v', 'quiet', '-clp:ErrorsOnly') 15
        if ($code -ne 0) { throw "$part could not be built. The errors are above." }
        # The tools have the server beside them.
        $output = [IO.Path]::Combine($source, 'bin', 'Debug', 'net10.0')
        $serverStartsWith = @(Join-Path $output 'Relay.Server.dll')
        $botStartsWith = @(Join-Path $output 'Relay.Tools.dll')
        $serverExe = $dotnet
        $botExe = $dotnet
    }
    elseif (Test-Path -LiteralPath (Join-Path $ready 'Relay.Server.exe') -PathType Leaf) {
        Write-Host '== use the ready-made server'
        $serverStartsWith = @()
        $botStartsWith = @()
        $serverExe = Join-Path $ready 'Relay.Server.exe'
        $botExe = Join-Path $ready 'Relay.Tools.exe'
    }
    else {
        throw 'The .NET 10 SDK was not found. The server needs it. Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run this again.'
    }

    if ($Rebuild -or (Test-GameIsOld)) { Build-Game }

    if ($BuildOnly) {
        Write-Host '== start the game for a moment'
        $log = Join-Path $Artifacts 'duel-smoke.log'
        if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
        $code = Invoke-Program $Game @('-relay-smoke-test', '-logFile', $log, '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720') 2
        if ($code -ne 0 -or -not (Test-Log $log 'Relay smoke test: OK')) {
            Show-LogProblems $log
            throw 'The game was built but did not start cleanly.'
        }
        Write-Host 'play-duel: BUILT'
    }
    else {
        $kit = 'practice'
        if ($RealKit) { $kit = 'real' }
        $replay = Join-Path $Artifacts 'duel-play.replay'
        $windows = @()
        $serverProcess = $null
        $botProcess = $null

        Write-Host ''
        Write-Host '  Right click: move or attack     S: stop     H: hold     Q W E R: cast toward the cursor'
        Write-Host '  Blue starts on the far left and red on the far right. Walk to the middle to meet.'
        Write-Host '  Close the game windows to stop.'
        Write-Host ''

        while ($true) {
            # One server plays one match. When it is done the next one is started, for whoever wants to play again.
            if ($null -eq $serverProcess -or $serverProcess.HasExited) {
                if ($null -ne $serverProcess -and $serverProcess.ExitCode -ne 0 -and ((Get-Date) - $serverStart).TotalSeconds -lt 3) {
                    throw 'The server stopped right after it started. What it said is above.'
                }
                if ($null -ne $botProcess -and -not $botProcess.HasExited) { $botProcess.Kill() }
                $serverStart = Get-Date
                $seed = Get-Random -Minimum 1 -Maximum 1000000
                $serverProcess = Start-Program $serverExe ($serverStartsWith + @('--port', "$Port", '--kit', $kit, '--seed', "$seed", '--replay', $replay)) -Tied
                if ($Bot) {
                    $botProcess = Start-Program $botExe ($botStartsWith + @('duel-client', "$Port", '1', '3', "$seed")) -Tied
                }
            }
            if ($windows.Count -eq 0) {
                if ($Bot) { $windows += Start-Window 0 'blue' 'middle' 1280 720 }
                else {
                    $windows += Start-Window 0 'blue' 'left' 944 531
                    $windows += Start-Window 3 'red' 'right' 944 531
                }
            }
            if (@($windows | Where-Object { -not $_.HasExited }).Count -eq 0) { break }
            Start-Sleep -Milliseconds 250
        }
        Write-Host 'play-duel: DONE'
    }
}
catch {
    $failed = $true
    Write-Host "play-duel: FAILED. $($_.Exception.Message)"
}
finally {
    foreach ($process in $Started) {
        try { if (-not $process.HasExited) { $process.Kill() } } catch { }
    }
}
if ($failed) {
    # Started with a double-click, the window would be gone before anyone can read why.
    if (-not $NoPause -and -not [Console]::IsInputRedirected) { [void](Read-Host 'Press Enter to close') }
    exit 1
}
exit 0
